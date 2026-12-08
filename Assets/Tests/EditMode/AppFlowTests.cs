using System.Linq;
using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // 004: FR-T01〜FR-T12 → T1〜T11
    public class AppFlowTests
    {
        static AppFlow NewFlow() => new AppFlow(new MatchSetup());

        static AppAction Go(AppFlow f, AppInput input, bool result = false) => f.Handle(input, result);

        // --- US1 ---

        [Test]
        public void StartsAtTitle()
        {
            var f = NewFlow();
            Assert.AreEqual(AppScreen.Title, f.Screen);
            Assert.AreEqual(0, f.Selection);
        }

        [Test]
        public void Title_Menu()
        {
            var f = NewFlow();
            Go(f, AppInput.Down);
            Go(f, AppInput.Down);
            Go(f, AppInput.Down);
            Go(f, AppInput.Down);
            Assert.AreEqual(3, f.Selection, "stops at the last item");
            Go(f, AppInput.Confirm);
            Assert.AreEqual(AppScreen.Rules, f.Screen);
            Go(f, AppInput.Back);
            Assert.AreEqual(AppScreen.Title, f.Screen);

            Go(f, AppInput.Up); Go(f, AppInput.Up); Go(f, AppInput.Up); Go(f, AppInput.Up);
            Go(f, AppInput.Confirm);
            Assert.AreEqual(AppScreen.Setup, f.Screen);
            Assert.AreEqual(GameMode.Classic, f.Mode);
        }

        static AppFlow AtSetup()
        {
            var f = NewFlow();
            Go(f, AppInput.Confirm);
            Assert.AreEqual(AppScreen.Setup, f.Screen);
            return f;
        }

        [Test]
        public void Setup_RowsFollowTheSetup()
        {
            var f = AtSetup();
            CollectionAssert.AreEqual(
                new[] { SetupRow.Count, SetupRow.Seat1, SetupRow.Seat2, SetupRow.Level, SetupRow.Start, SetupRow.Back },
                f.SetupRows.ToArray());

            f.Setup.ToggleSeat(0); // all CPU → speed row appears
            CollectionAssert.AreEqual(
                new[] { SetupRow.Count, SetupRow.Seat1, SetupRow.Seat2, SetupRow.Level, SetupRow.Speed, SetupRow.Start, SetupRow.Back },
                f.SetupRows.ToArray());
        }

        [Test]
        public void Setup_LeftRightChangeValues()
        {
            var f = AtSetup();
            Go(f, AppInput.Right);                 // count 3
            Assert.AreEqual(3, f.Setup.PlayerCount);
            Go(f, AppInput.Down);                  // Seat1
            Go(f, AppInput.Right);                 // P1 → CPU
            Assert.AreEqual(PlayerKind.Cpu, f.Setup.Seat(0));
            Go(f, AppInput.Down); Go(f, AppInput.Down); Go(f, AppInput.Down); // Seat2, Seat3, Level
            Assert.AreEqual(SetupRow.Level, f.SetupRows[f.Selection]);
            Go(f, AppInput.Left);
            Assert.AreEqual(CpuLevel.Weak, f.Setup.CpuLevel);
            Go(f, AppInput.Down);                  // Speed (all CPU)
            Assert.AreEqual(SetupRow.Speed, f.SetupRows[f.Selection]);
            Go(f, AppInput.Confirm);               // confirm on a value row = right
            Assert.AreEqual(2, f.Setup.SpectateSpeed);
        }

        [Test]
        public void Setup_ChooseSetsTheClickedOption()
        {
            var f = AtSetup();
            f.Choose(0, 2);                          // count: 2,3,4 → 4
            Assert.AreEqual(4, f.Setup.PlayerCount);
            Assert.AreEqual(2, f.OptionIndex(SetupRow.Count));
            f.Choose(1, 1);                          // P1 → CPU
            Assert.AreEqual(PlayerKind.Cpu, f.Setup.Seat(0));
            Assert.AreEqual(1, f.Selection);
            f.Choose(1, 1);                          // same choice keeps it
            Assert.AreEqual(PlayerKind.Cpu, f.Setup.Seat(0));
            int level = f.SetupRows.ToList().IndexOf(SetupRow.Level);
            f.Choose(level, 2);
            Assert.AreEqual(CpuLevel.Strong, f.Setup.CpuLevel);
            f.Choose(level, 9);                      // out of range: nothing
            Assert.AreEqual(CpuLevel.Strong, f.Setup.CpuLevel);
            Assert.AreEqual(3, f.OptionCount(SetupRow.Count));
            Assert.AreEqual(0, f.OptionCount(SetupRow.Start));
        }

        [Test]
        public void Setup_SelectionStaysInRangeWhenRowsShrink()
        {
            var f = AtSetup();
            Go(f, AppInput.Right); Go(f, AppInput.Right);   // 4 players
            for (int i = 0; i < 20; i++) Go(f, AppInput.Down);
            Assert.AreEqual(SetupRow.Back, f.SetupRows[f.Selection]);
            for (int i = 0; i < 20; i++) Go(f, AppInput.Up);
            Go(f, AppInput.Left); Go(f, AppInput.Left);     // 2 players
            for (int i = 0; i < 20; i++) Go(f, AppInput.Down);
            Assert.That(f.Selection, Is.LessThan(f.SetupRows.Count));
        }

        [Test]
        public void Setup_StartAndBack()
        {
            var f = AtSetup();
            int start = f.SetupRows.ToList().IndexOf(SetupRow.Start);
            for (int i = 0; i < start; i++) Go(f, AppInput.Down);
            Assert.AreEqual(AppAction.StartMatch, Go(f, AppInput.Confirm));
            Assert.AreEqual(AppScreen.Playing, f.Screen);

            var g = AtSetup();
            Go(g, AppInput.Back);
            Assert.AreEqual(AppScreen.Title, g.Screen);

            var h = AtSetup();
            Assert.AreEqual(AppAction.None, h.Click(h.SetupRows.ToList().IndexOf(SetupRow.Back), false));
            Assert.AreEqual(AppScreen.Title, h.Screen);
        }

        [Test]
        public void Click_SelectsAndConfirms()
        {
            var f = NewFlow();
            f.Click(0, false);
            Assert.AreEqual(AppScreen.Setup, f.Screen);
            f.Click(0, false);                      // count row: click = right
            Assert.AreEqual(3, f.Setup.PlayerCount);
        }

        [Test]
        public void Click_OnTheBackSideOfAValue_StepsItBack()
        {
            var f = AtSetup();
            f.Click(0, false, step: -1);            // count 2 → stays 2 (minimum)
            Assert.AreEqual(2, f.Setup.PlayerCount);
            f.Click(0, false, step: 1);
            f.Click(0, false, step: 1);
            Assert.AreEqual(4, f.Setup.PlayerCount);
            f.Click(0, false, step: -1);
            Assert.AreEqual(3, f.Setup.PlayerCount);

            int level = f.SetupRows.ToList().IndexOf(SetupRow.Level);
            f.Setup.ChangeLevel(-5);                // Weak
            f.Click(level, false, step: 1);
            Assert.AreEqual(CpuLevel.Normal, f.Setup.CpuLevel);
            f.Click(level, false, step: -1);
            Assert.AreEqual(CpuLevel.Weak, f.Setup.CpuLevel, "the back side returns to the previous level");
            Assert.AreEqual(level, f.Selection);
        }

        [Test]
        public void Click_BackSide_OnStartOrBack_DoesNotStartOrLeave()
        {
            var f = AtSetup();
            int start = f.SetupRows.ToList().IndexOf(SetupRow.Start);
            Assert.AreEqual(AppAction.None, f.Click(start, false, step: -1));
            Assert.AreEqual(AppScreen.Setup, f.Screen);
        }

        [Test]
        public void Point_SelectsWithoutConfirming()
        {
            var f = NewFlow();
            Assert.IsTrue(f.Point(1, false));
            Assert.AreEqual(1, f.Selection);
            Assert.AreEqual(AppScreen.Title, f.Screen);

            var g = AtSetup();
            Assert.IsTrue(g.Point(2, false));
            Assert.AreEqual(2, g.Selection);
            Assert.AreEqual(2, g.Setup.PlayerCount, "pointing changes no value");
        }

        [Test]
        public void Point_WhilePlayingWithoutResult_DoesNothing()
        {
            var f = Playing();
            Assert.IsFalse(f.Point(1, false));
            Assert.AreEqual(AppAction.None, f.Click(1, false));
            Assert.AreEqual(AppScreen.Playing, f.Screen);
        }

        [Test]
        public void TitleRules_ClickReturnsToTitle()
        {
            var f = NewFlow();
            Go(f, AppInput.Down); Go(f, AppInput.Down); Go(f, AppInput.Down);
            Go(f, AppInput.Confirm);
            Assert.AreEqual(AppScreen.Rules, f.Screen);
            f.Click(0, false);
            Assert.AreEqual(AppScreen.Title, f.Screen);
        }

        [Test]
        public void Title_LeftRightPicksMode()
        {
            var f = NewFlow();
            Go(f, AppInput.Right);
            Assert.AreEqual(1, f.Selection);
            Go(f, AppInput.Left);
            Assert.AreEqual(0, f.Selection);
            Go(f, AppInput.Right); Go(f, AppInput.Right); Go(f, AppInput.Right); Go(f, AppInput.Right);
            Assert.AreEqual(3, f.Selection, "stops at ルール, the last panel");
            Go(f, AppInput.Left);
            Assert.AreEqual(2, f.Selection);
        }

        [Test]
        public void TitleRules_SwitchModes()
        {
            var f = NewFlow();
            Go(f, AppInput.Down); Go(f, AppInput.Down); Go(f, AppInput.Down); Go(f, AppInput.Confirm);
            Assert.IsTrue(f.RulesFromTitle);
            Assert.AreEqual(GameMode.Classic, f.RulesMode);
            Go(f, AppInput.Right);
            Assert.AreEqual(GameMode.Poker, f.RulesMode);
            Go(f, AppInput.Right);
            Assert.AreEqual(GameMode.Thirteen, f.RulesMode);
            Go(f, AppInput.Right);
            Assert.AreEqual(GameMode.Thirteen, f.RulesMode, "stops at the last tab");
            Go(f, AppInput.Left); Go(f, AppInput.Left); Go(f, AppInput.Left);
            Assert.AreEqual(GameMode.Classic, f.RulesMode, "stops at the first tab");
            f.ShowRulesOf(GameMode.Poker);
            Assert.AreEqual(GameMode.Poker, f.RulesMode);
            Go(f, AppInput.Back);
            Assert.AreEqual(AppScreen.Title, f.Screen);
        }

        [Test]
        public void GameRules_ShowTheModeBeingPlayed()
        {
            var f = Playing();
            f.Side(SideItem.Rules, false);
            Assert.IsFalse(f.RulesFromTitle);
            Assert.AreEqual(GameMode.Classic, f.RulesMode);
            Go(f, AppInput.Right);
            f.ShowRulesOf(GameMode.Poker);
            Assert.AreEqual(GameMode.Classic, f.RulesMode, "no switching during a match");
        }

        [Test]
        public void Result_PointThenClick()
        {
            var f = Playing();
            Assert.IsTrue(f.Point(1, true));
            Assert.AreEqual(1, f.Selection);
            Assert.AreEqual(AppAction.QuitMatch, f.Click(1, true));
            Assert.AreEqual(AppScreen.Title, f.Screen);
        }

        [Test]
        public void MenuScreens_DoNotPassInputToTheGame()
        {
            var f = NewFlow();
            foreach (var screen in new[] { AppScreen.Title, AppScreen.Setup, AppScreen.Rules })
            {
                if (screen == AppScreen.Setup) Go(f, AppInput.Confirm);
                if (screen == AppScreen.Rules) { Go(f, AppInput.Back); Go(f, AppInput.Down); Go(f, AppInput.Down); Go(f, AppInput.Down); Go(f, AppInput.Confirm); }
                Assert.AreEqual(screen, f.Screen);
                Assert.AreNotEqual(AppAction.PassToGame, Go(f, AppInput.Restart), screen.ToString());
            }
        }

        static AppFlow Playing()
        {
            var f = AtSetup();
            int start = f.SetupRows.ToList().IndexOf(SetupRow.Start);
            for (int i = 0; i < start; i++) Go(f, AppInput.Down);
            Go(f, AppInput.Confirm);
            return f;
        }

        [Test]
        public void Playing_PassesInputToTheGame()
        {
            var f = Playing();
            Assert.AreEqual(AppAction.PassToGame, Go(f, AppInput.Right));
            Assert.AreEqual(AppAction.PassToGame, Go(f, AppInput.Confirm));
            Assert.AreEqual(AppAction.PassToGame, Go(f, AppInput.Restart));
        }

        // --- US2 ---

        [Test]
        public void Esc_PausesAndResumes()
        {
            var f = Playing();
            Assert.AreEqual(AppAction.None, Go(f, AppInput.Back));
            Assert.AreEqual(AppScreen.Paused, f.Screen);
            Assert.AreNotEqual(AppAction.PassToGame, Go(f, AppInput.Restart));
            Go(f, AppInput.Back);
            Assert.AreEqual(AppScreen.Playing, f.Screen);
        }

        [Test]
        public void Pause_Menu()
        {
            var f = Playing();
            Go(f, AppInput.Back);
            Assert.AreEqual(AppAction.None, Go(f, AppInput.Confirm), "continue");
            Assert.AreEqual(AppScreen.Playing, f.Screen);

            Go(f, AppInput.Back);
            Go(f, AppInput.Down); Go(f, AppInput.Down);
            Assert.AreEqual(AppAction.Restart, Go(f, AppInput.Confirm));
            Assert.AreEqual(AppScreen.Playing, f.Screen);

            Go(f, AppInput.Back);
            Assert.AreEqual(0, f.Selection, "the pause menu opens at 'continue'");
            Go(f, AppInput.Down); Go(f, AppInput.Down); Go(f, AppInput.Down);
            Assert.AreEqual(AppAction.QuitMatch, Go(f, AppInput.Confirm));
            Assert.AreEqual(AppScreen.Title, f.Screen);
        }

        [Test]
        public void ResultCard_Choices()
        {
            var f = Playing();
            Assert.AreEqual(AppAction.None, Go(f, AppInput.Back, result: true), "Esc does not pause over the result card");
            Assert.AreEqual(AppScreen.Playing, f.Screen);
            Assert.AreEqual(0, f.Selection);
            Assert.AreEqual(AppAction.Restart, Go(f, AppInput.Confirm, result: true));

            Go(f, AppInput.Right, result: true);
            Assert.AreEqual(1, f.Selection);
            Assert.AreEqual(AppAction.QuitMatch, Go(f, AppInput.Confirm, result: true));
            Assert.AreEqual(AppScreen.Title, f.Screen);

            var g = Playing();
            Assert.AreEqual(AppAction.Restart, Go(g, AppInput.Restart, result: true));
            Assert.AreEqual(AppAction.QuitMatch, g.Click(1, true));
        }

        // --- 006 ポーカー衰弱 (P15, P16, research R6) ---

        static AppFlow PokerSetupScreen()
        {
            var f = NewFlow();
            Go(f, AppInput.Down);
            Go(f, AppInput.Confirm);
            return f;
        }

        [Test]
        public void Title_PokerOpensItsOwnSetup()
        {
            var f = PokerSetupScreen();
            Assert.AreEqual(AppScreen.Setup, f.Screen);
            Assert.AreEqual(GameMode.Poker, f.Mode);
            Assert.AreSame(f.PokerSetup, f.Setup);
            Assert.AreEqual(1, f.Setup.PlayerCount, "ポーカー衰弱 starts with one player");
        }

        [Test]
        public void PokerSolo_SetupHasCountStartBack()
        {
            var f = PokerSetupScreen();
            CollectionAssert.AreEqual(new[] { SetupRow.Count, SetupRow.Start, SetupRow.Back }, f.SetupRows.ToArray());
            Go(f, AppInput.Right);
            Assert.AreEqual(2, f.Setup.PlayerCount);
            Assert.Contains(SetupRow.Level, f.SetupRows.ToList());
            Go(f, AppInput.Left); Go(f, AppInput.Left);
            Assert.AreEqual(1, f.Setup.PlayerCount, "1 is the least for ポーカー衰弱");
        }

        [Test]
        public void ClassicStillNeedsTwo()
        {
            var f = AtSetup();
            Go(f, AppInput.Left); Go(f, AppInput.Left);
            Assert.AreEqual(2, f.Setup.PlayerCount);
        }

        [Test]
        public void ModesKeepTheirOwnSetup()
        {
            var f = PokerSetupScreen();
            Go(f, AppInput.Right); Go(f, AppInput.Right);   // poker: 3 players
            Go(f, AppInput.Back);
            Go(f, AppInput.Up);
            Go(f, AppInput.Confirm);                         // classic
            Assert.AreEqual(GameMode.Classic, f.Mode);
            Assert.AreEqual(2, f.Setup.PlayerCount);
            Assert.AreEqual(3, f.PokerSetup.PlayerCount);
        }

        // --- 008 13衰弱 (T11, T12, T14, research R5) ---

        static AppFlow ThirteenSetupScreen()
        {
            var f = NewFlow();
            Go(f, AppInput.Right); Go(f, AppInput.Right);
            Go(f, AppInput.Confirm);
            return f;
        }

        [Test]
        public void Title_ThirteenOpensItsOwnSetup()
        {
            var f = ThirteenSetupScreen();
            Assert.AreEqual(AppScreen.Setup, f.Screen);
            Assert.AreEqual(GameMode.Thirteen, f.Mode);
            Assert.AreSame(f.ThirteenSetup, f.Setup);
            Assert.AreEqual(2, f.Setup.PlayerCount);
            Go(f, AppInput.Left); Go(f, AppInput.Left);
            Assert.AreEqual(2, f.Setup.PlayerCount, "13衰弱 needs two players");
            for (int i = 0; i < 5; i++) Go(f, AppInput.Right);
            Assert.AreEqual(4, f.Setup.PlayerCount);
        }

        [Test]
        public void Thirteen_KeepsItsOwnSetup()
        {
            var f = ThirteenSetupScreen();
            Go(f, AppInput.Right);                           // 13衰弱: 3 players
            Go(f, AppInput.Back);
            Go(f, AppInput.Left); Go(f, AppInput.Left);
            Go(f, AppInput.Confirm);                         // classic
            Assert.AreEqual(GameMode.Classic, f.Mode);
            Assert.AreEqual(2, f.Setup.PlayerCount);
            Assert.AreEqual(3, f.ThirteenSetup.PlayerCount);
        }

        [Test]
        public void Thirteen_RulesDuringAMatch_ShowThirteen()
        {
            var f = ThirteenSetupScreen();
            int start = f.SetupRows.ToList().IndexOf(SetupRow.Start);
            for (int i = 0; i < start; i++) Go(f, AppInput.Down);
            Assert.AreEqual(AppAction.StartMatch, Go(f, AppInput.Confirm));
            f.Side(SideItem.Rules, false);
            Assert.AreEqual(GameMode.Thirteen, f.RulesMode);
        }

        [Test]
        public void Call_IsConfirmOnMenus_AndPassesToTheGameWhilePlaying()
        {
            var f = NewFlow();
            Go(f, AppInput.Call);
            Assert.AreEqual(AppScreen.Setup, f.Screen, "Enter confirms on the title");
            var p = Playing();
            Assert.AreEqual(AppAction.PassToGame, Go(p, AppInput.Call));
            Assert.AreEqual(AppAction.Restart, Go(p, AppInput.Call, result: true), "Enter confirms on the result card");
        }

        // --- 007 右端のメニューとルール (E4, E5, R1〜R4) ---

        [Test]
        public void Side_RestartAndTitle()
        {
            var f = Playing();
            Assert.AreEqual(AppAction.Restart, f.Side(SideItem.Restart, false));
            Assert.AreEqual(AppScreen.Playing, f.Screen);
            Assert.AreEqual(AppAction.QuitMatch, f.Side(SideItem.Title, false));
            Assert.AreEqual(AppScreen.Title, f.Screen);
        }

        [Test]
        public void Side_OnlyWhilePlayingWithoutResult()
        {
            var f = Playing();
            Assert.AreEqual(AppAction.None, f.Side(SideItem.Title, true), "not over the result card");
            Assert.AreEqual(AppScreen.Playing, f.Screen);
            Go(f, AppInput.Back);
            Assert.AreEqual(AppAction.None, f.Side(SideItem.Rules, false), "not while paused");
            Assert.AreEqual(AppScreen.Paused, f.Screen);
            var g = NewFlow();
            Assert.AreEqual(AppAction.None, g.Side(SideItem.Rules, false));
            Assert.AreEqual(AppScreen.Title, g.Screen);
        }

        [Test]
        public void Rules_FromSide_BackToPlaying()
        {
            var f = Playing();
            f.Side(SideItem.Rules, false);
            Assert.AreEqual(AppScreen.Rules, f.Screen);
            Assert.AreNotEqual(AppAction.PassToGame, Go(f, AppInput.Left), "no board input while reading the rules");
            Assert.AreEqual(AppScreen.Rules, f.Screen);
            Go(f, AppInput.Back);
            Assert.AreEqual(AppScreen.Playing, f.Screen);

            f.Side(SideItem.Rules, false);
            Go(f, AppInput.Call);
            Assert.AreEqual(AppScreen.Playing, f.Screen, "Enter closes the rules too");

            f.Side(SideItem.Rules, false);
            f.Click(0, false);
            Assert.AreEqual(AppScreen.Playing, f.Screen, "a click on もどる");
        }

        [Test]
        public void Rules_FromPause_BackToPause()
        {
            var f = Playing();
            Go(f, AppInput.Back);
            Go(f, AppInput.Down);
            Assert.AreEqual(AppAction.None, Go(f, AppInput.Confirm));
            Assert.AreEqual(AppScreen.Rules, f.Screen);
            Go(f, AppInput.Confirm);
            Assert.AreEqual(AppScreen.Paused, f.Screen);
            Assert.AreEqual(1, f.Selection, "back on ルール");
        }
    }
}
