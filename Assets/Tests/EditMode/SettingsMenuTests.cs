using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // 002: FR-S09〜FR-S11 → S7, S9。003: FR-H15, FR-H16, FR-H18 → H8, H11, H12（6行のメニューに書き換え）
    public class SettingsMenuTests
    {
        [Test]
        public void StartsClosed_WithTheGivenValues()
        {
            var menu = new SettingsMenu(CustomMode.SakiyomiChance, true);
            Assert.IsFalse(menu.IsOpen);
            Assert.AreEqual(CustomMode.SakiyomiChance, menu.Mode);
            Assert.IsTrue(menu.ShowExpectation);
        }

        [Test]
        public void InvalidMode_BecomesNormal()
        {
            Assert.AreEqual(CustomMode.Normal, new SettingsMenu((CustomMode)42).Mode);
        }

        [Test]
        public void Toggle_OpensAtTheCurrentMode_AndCloses()
        {
            var menu = new SettingsMenu(CustomMode.Merihari);
            menu.Toggle();
            Assert.IsTrue(menu.IsOpen);
            Assert.AreEqual(4, menu.Selection);

            menu.Toggle();
            Assert.IsFalse(menu.IsOpen);
        }

        [Test]
        public void Move_StopsAtBothEnds_IncludingTheExpectationRow()
        {
            var menu = new SettingsMenu(CustomMode.Off);
            menu.Toggle();
            menu.Move(-1);
            Assert.AreEqual(0, menu.Selection);
            for (int i = 0; i < 10; i++) menu.Move(1);
            Assert.AreEqual(SettingsMenu.ExpectationRow, menu.Selection);
            Assert.AreEqual(5, SettingsMenu.ExpectationRow);
        }

        [Test]
        public void Confirm_OnAModeRow_SetsTheMode()
        {
            var menu = new SettingsMenu(CustomMode.Normal);
            menu.Toggle();
            menu.Move(1);
            Assert.AreEqual(CustomMode.Normal, menu.Mode, "moving alone does not change the mode");
            menu.Confirm();
            Assert.AreEqual(CustomMode.SakibareMode, menu.Mode);
        }

        [Test]
        public void Confirm_OnTheExpectationRow_FlipsTheDisplay_AndKeepsTheMode()
        {
            var menu = new SettingsMenu(CustomMode.Normal);
            menu.Toggle();
            for (int i = 0; i < 10; i++) menu.Move(1);
            menu.Confirm();
            Assert.IsTrue(menu.ShowExpectation);
            Assert.AreEqual(CustomMode.Normal, menu.Mode);
            menu.Confirm();
            Assert.IsFalse(menu.ShowExpectation);
        }

        [Test]
        public void SelectAt_SelectsAndConfirms_IgnoringOutOfRange()
        {
            var menu = new SettingsMenu(CustomMode.Normal);
            menu.Toggle();
            menu.SelectAt(4);
            Assert.AreEqual(4, menu.Selection);
            Assert.AreEqual(CustomMode.Merihari, menu.Mode);

            menu.SelectAt(5);
            Assert.IsTrue(menu.ShowExpectation);

            menu.SelectAt(6);
            menu.SelectAt(-1);
            Assert.AreEqual(CustomMode.Merihari, menu.Mode);
            Assert.IsTrue(menu.ShowExpectation);
        }

        [Test]
        public void WhileClosed_MoveConfirmAndSelectDoNothing()
        {
            var menu = new SettingsMenu(CustomMode.Normal);
            menu.Move(1);
            menu.Confirm();
            menu.SelectAt(0);
            menu.SelectAt(5);
            Assert.AreEqual(CustomMode.Normal, menu.Mode);
            Assert.IsFalse(menu.ShowExpectation);
            Assert.IsFalse(menu.IsOpen);
        }

        [Test]
        public void ReopeningAfterMovingWithoutConfirm_StartsAtTheConfirmedMode()
        {
            var menu = new SettingsMenu(CustomMode.Normal);
            menu.Toggle();
            menu.Move(2);
            menu.Toggle();
            menu.Toggle();
            Assert.AreEqual(1, menu.Selection);
        }
    }
}
