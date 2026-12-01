using System;
using MemoryMatch.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace MemoryMatch.Unity
{
    /// <summary>
    /// One playing card on the table (v5, FR-024〜FR-026, FR-030). The root stays at the card's place and
    /// keeps a faint empty-slot outline; the body lifts to flip and slides to a player's pile when matched.
    /// Holds no rules; it draws the state MemoryGame gives it.
    /// </summary>
    public sealed class CardView : MonoBehaviour
    {
        public const float Width = 1.18f;
        public const float Height = 1.64f;
        // Half the spread of the suit marks on A–10 (PipLayout's unit box maps to this).
        const float PipSpreadX = 0.235f;
        const float PipSpreadY = 0.47f;
        const int AceSuitSize = 120;
        const int FaceSuitSize = 46;
        const int PipSize = 44;
        public const float FlipDuration = 0.26f;
        const float FlyDuration = 0.55f;
        const float PileScale = 0.5f;
        const int RestOrder = 0;
        const int LiftOrder = 50;
        const int FlyOrder = 100;

        static readonly string[] SuitGlyphs = { "♠", "♥", "♦", "♣" }; // ♠ ♥ ♦ ♣

        public Transform body;
        public SortingGroup sorting;
        public SpriteRenderer slot;
        public SpriteRenderer shadow;
        public SpriteRenderer face;
        public SpriteRenderer back;
        public TextMesh centerSuit;
        public TextMesh rankTopLeft;
        public TextMesh suitTopLeft;
        public TextMesh rankBottomRight;
        public TextMesh suitBottomRight;
        public TextMesh[] pips = new TextMesh[10];
        public TextMesh faceRank;
        public SpriteRenderer faceFrame;
        /// <summary>Red halo for the Pokyun pre-notice (002 FR-S02).</summary>
        public SpriteRenderer glow;

        CardState shownState = CardState.FaceDown;
        int shownCard = -1;
        CardState targetState = CardState.FaceDown;
        int targetCard = -1;

        float flipTime = -1f;
        bool swapped;

        float flyTime = -1f;
        float flyDelay;
        Vector3 flyFrom;
        Vector3 flyTo;
        float flyAngle;
        Action onArrive;
        bool away;

        public bool IsMoving => flipTime >= 0f || flyTime >= 0f;

        void Awake()
        {
            face.sprite = CardArt.Face;
            back.sprite = CardArt.Back;
            shadow.sprite = CardArt.Shadow;
            slot.sprite = CardArt.Slot;
            faceFrame.sprite = CardArt.FaceFrame;
            glow.sprite = CardArt.Glow;
            HidePokyun();
            slot.color = new Color(CardArt.TextSoft.r, CardArt.TextSoft.g, CardArt.TextSoft.b, 0.13f);
            ResetBody();
            Draw(CardState.FaceDown, -1);
        }

        /// <summary>Sets what the card should show; flips are animated.</summary>
        public void Render(CardState state, int visibleCard)
        {
            targetState = state;
            targetCard = visibleCard;
            if (away || flyTime >= 0f) return;

            bool targetUp = state != CardState.FaceDown;
            bool shownUp = shownState != CardState.FaceDown;
            if (targetUp != shownUp && flipTime < 0f)
            {
                flipTime = 0f;
                swapped = false;
            }
            else if (flipTime < 0f && (state != shownState || visibleCard != shownCard))
            {
                Draw(state, visibleCard);
            }
        }

        /// <summary>After a short look, slides the card to a pile and hides it there.</summary>
        public void FlyTo(Vector3 target, float delay, Action arrived)
        {
            flyTime = 0f;
            flyDelay = delay;
            flyTo = target;
            flyAngle = UnityEngine.Random.Range(-9f, 9f);
            onArrive = arrived;
        }

        /// <summary>
        /// Pokyun: the face-down card's edge lights up red (002 FR-S02). <paramref name="elapsed"/> is seconds
        /// since the pre-notice started: a sharp flash, then a quick pulse until it ends.
        /// </summary>
        public void ShowPokyun(float elapsed)
        {
            float flash = Mathf.Clamp01(elapsed / 0.06f);
            float pulse = 0.8f + 0.2f * Mathf.Cos(elapsed * Mathf.PI * 2f * 3.5f);
            glow.enabled = true;
            glow.color = new Color(CardArt.GlowRed.r, CardArt.GlowRed.g, CardArt.GlowRed.b, flash * pulse);
            float s = 1f + 0.05f * pulse;
            glow.transform.localScale = new Vector3(s, s, 1f);
        }

        public void HidePokyun()
        {
            glow.enabled = false;
        }

        /// <summary>Shows a state at once on the table, cancelling all motion (used on restart).</summary>
        public void Snap(CardState state, int visibleCard)
        {
            targetState = state;
            targetCard = visibleCard;
            flipTime = flyTime = -1f;
            away = false;
            onArrive = null;
            ResetBody();
            Draw(state, visibleCard);
        }

        void ResetBody()
        {
            body.gameObject.SetActive(true);
            body.localPosition = Vector3.zero;
            body.localRotation = Quaternion.identity;
            body.localScale = Vector3.one;
            sorting.sortingOrder = RestOrder;
            SetShadow(0f);
        }

        void SetShadow(float lift)
        {
            shadow.transform.localPosition = new Vector3(0.025f + 0.07f * lift, -0.045f - 0.10f * lift, 0f);
            shadow.color = new Color(0f, 0f, 0f, Mathf.Lerp(0.55f, 0.38f, lift));
            float s = 1f + 0.06f * lift;
            shadow.transform.localScale = new Vector3(s, s, 1f);
        }

        void Update()
        {
            float dt = Time.deltaTime;

            if (flyTime >= 0f)
            {
                flyTime += dt;
                if (flyTime < flyDelay)
                {
                    FinishFlipIfNeeded(dt);
                    return;
                }
                if (flyTime - dt < flyDelay)
                {
                    flipTime = -1f;
                    Draw(CardState.FaceUp, targetCard >= 0 ? targetCard : shownCard);
                    flyFrom = body.position;
                    sorting.sortingOrder = FlyOrder;
                }
                float p = Mathf.Clamp01((flyTime - flyDelay) / FlyDuration);
                float k = Ease.InOutCubic(p);
                float lift = Ease.Bump(p);
                body.position = Vector3.Lerp(flyFrom, flyTo, k) + new Vector3(0f, 0.25f * lift, 0f);
                float scale = Mathf.Lerp(1f, PileScale, k) * (1f + 0.05f * lift);
                body.localScale = new Vector3(scale, scale, 1f);
                body.localRotation = Quaternion.Euler(0f, 0f, flyAngle * k);
                SetShadow(lift);
                if (p >= 1f)
                {
                    flyTime = -1f;
                    away = true;
                    body.gameObject.SetActive(false);
                    onArrive?.Invoke();
                    onArrive = null;
                }
                return;
            }

            FinishFlipIfNeeded(dt);
        }

        void FinishFlipIfNeeded(float dt)
        {
            if (flipTime < 0f) return;

            flipTime += dt;
            float p = flipTime / FlipDuration;
            if (p >= 0.5f && !swapped)
            {
                Draw(targetState, targetCard);
                swapped = true;
            }
            if (p >= 1f)
            {
                flipTime = -1f;
                body.localScale = Vector3.one;
                body.localPosition = Vector3.zero;
                sorting.sortingOrder = RestOrder;
                SetShadow(0f);
                if (shownState != targetState || shownCard != targetCard) Draw(targetState, targetCard);
                return;
            }

            float lift = Ease.Bump(p);
            sorting.sortingOrder = LiftOrder;
            body.localPosition = new Vector3(0f, 0.07f * lift, 0f);
            float s = 1f + 0.06f * lift;
            body.localScale = new Vector3(s * Mathf.Max(0.02f, Mathf.Abs(Mathf.Cos(p * Mathf.PI))), s, 1f);
            SetShadow(lift);
        }

        void Draw(CardState state, int card)
        {
            shownState = state;
            shownCard = card;
            bool up = state != CardState.FaceDown && card >= 0;

            back.enabled = !up;
            face.enabled = up;
            int rankValue = up ? Card.Rank(card) : 0;
            bool isFace = rankValue > 10;
            var layout = PipLayout.For(rankValue);

            rankTopLeft.gameObject.SetActive(up);
            suitTopLeft.gameObject.SetActive(up);
            rankBottomRight.gameObject.SetActive(up);
            suitBottomRight.gameObject.SetActive(up);
            // The ace's single mark is drawn large; J, Q and K show a framed letter with the suit under it.
            centerSuit.gameObject.SetActive(rankValue == 1 || isFace);
            faceRank.gameObject.SetActive(isFace);
            faceFrame.enabled = isFace;
            for (int i = 0; i < pips.Length; i++)
            {
                pips[i].gameObject.SetActive(rankValue > 1 && i < layout.Length);
            }
            if (!up) return;

            var ink = Card.IsRed(card) ? CardArt.CardRed : CardArt.Ink;
            string suit = SuitGlyphs[Card.Suit(card)];
            string rank = Card.RankLabel(card);
            rankTopLeft.text = rank;
            rankBottomRight.text = rank;
            suitTopLeft.text = suit;
            suitBottomRight.text = suit;
            rankTopLeft.color = rankBottomRight.color = suitTopLeft.color = suitBottomRight.color = ink;

            centerSuit.text = suit;
            centerSuit.color = ink;
            centerSuit.fontSize = (rankValue == 1 ? AceSuitSize : FaceSuitSize) * 2;
            centerSuit.transform.localPosition = new Vector3(0f, rankValue == 1 ? 0f : -0.3f, 0f);
            faceRank.text = rank;
            faceRank.color = ink;

            if (rankValue == 1) return;
            for (int i = 0; i < layout.Length; i++)
            {
                var pip = pips[i];
                pip.text = suit;
                pip.color = ink;
                pip.transform.localPosition = new Vector3(layout[i].X * PipSpreadX, layout[i].Y * PipSpreadY, 0f);
                pip.transform.localRotation = layout[i].Flipped ? Quaternion.Euler(0f, 0f, 180f) : Quaternion.identity;
            }
        }

        /// <summary>Builds the card object and its parts (used by the scene builder).</summary>
        public static CardView Create(string name, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            var view = go.AddComponent<CardView>();

            view.slot = UiText.Sprite("Slot", go.transform, null, Color.clear, -5);

            var bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(go.transform, false);
            view.body = bodyGo.transform;
            view.sorting = bodyGo.AddComponent<SortingGroup>();

            view.shadow = UiText.Sprite("Shadow", view.body, null, new Color(0f, 0f, 0f, 0.5f), -1);
            view.glow = UiText.Sprite("Glow", view.body, null, Color.clear, 0);
            view.back = UiText.Sprite("Back", view.body, null, Color.white, 1);
            view.face = UiText.Sprite("Face", view.body, null, Color.white, 1);

            float left = -Width / 2f + 0.115f;
            float top = Height / 2f - 0.08f;
            view.rankTopLeft = UiText.Create("RankTL", view.body, "", 40, TextAnchor.UpperCenter, 2, CardArt.Ink, FontRole.Serif);
            view.rankTopLeft.transform.localPosition = new Vector3(left, top, 0f);
            view.suitTopLeft = UiText.Create("SuitTL", view.body, "", 30, TextAnchor.UpperCenter, 2, CardArt.Ink);
            view.suitTopLeft.transform.localPosition = new Vector3(left, top - 0.25f, 0f);

            var br = new GameObject("CornerBR").transform;
            br.SetParent(view.body, false);
            br.localRotation = Quaternion.Euler(0f, 0f, 180f);
            view.rankBottomRight = UiText.Create("RankBR", br, "", 40, TextAnchor.UpperCenter, 2, CardArt.Ink, FontRole.Serif);
            view.rankBottomRight.transform.localPosition = new Vector3(left, top, 0f);
            view.suitBottomRight = UiText.Create("SuitBR", br, "", 30, TextAnchor.UpperCenter, 2, CardArt.Ink);
            view.suitBottomRight.transform.localPosition = new Vector3(left, top - 0.25f, 0f);

            for (int i = 0; i < view.pips.Length; i++)
            {
                view.pips[i] = UiText.Create($"Pip{i}", view.body, "", PipSize, TextAnchor.MiddleCenter, 2, CardArt.Ink);
            }

            view.faceFrame = UiText.Sprite("FaceFrame", view.body, null, CardArt.Gold, 2);
            view.faceRank = UiText.Create("FaceRank", view.body, "", 88, TextAnchor.MiddleCenter, 2, CardArt.Ink, FontRole.Serif);
            view.faceRank.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            view.centerSuit = UiText.Create("CenterSuit", view.body, "", AceSuitSize, TextAnchor.MiddleCenter, 2, CardArt.Ink);
            return view;
        }
    }
}
