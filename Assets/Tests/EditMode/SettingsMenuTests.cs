using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // 005: the settings screen — three flip-back speeds and the miss-penalty switch.
    public class SettingsMenuTests
    {
        [Test]
        public void Defaults_NormalSpeed_PenaltyOn_Closed()
        {
            var menu = new SettingsMenu();
            Assert.IsFalse(menu.IsOpen);
            Assert.AreEqual(FlipBackSpeed.Normal, menu.Speed);
            Assert.IsTrue(menu.MissPenalty);
            Assert.AreEqual(1.0f, menu.FlipBackDelay);
        }

        [Test]
        public void StartsWithTheGivenValues()
        {
            var menu = new SettingsMenu(FlipBackSpeed.Slow, false);
            Assert.AreEqual(FlipBackSpeed.Slow, menu.Speed);
            Assert.IsFalse(menu.MissPenalty);
        }

        [Test]
        public void InvalidSpeed_BecomesNormal()
        {
            Assert.AreEqual(FlipBackSpeed.Normal, new SettingsMenu((FlipBackSpeed)42).Speed);
            Assert.AreEqual(FlipBackSpeed.Normal, SettingsMenu.Normalize(-1));
        }

        [Test]
        public void Delays_FastIsShorterThanNormal_SlowIsLonger()
        {
            Assert.Less(SettingsMenu.Delay(FlipBackSpeed.Fast), SettingsMenu.Delay(FlipBackSpeed.Normal));
            Assert.Greater(SettingsMenu.Delay(FlipBackSpeed.Slow), SettingsMenu.Delay(FlipBackSpeed.Normal));
        }

        [Test]
        public void Toggle_OpensAtTheCurrentSpeed_AndCloses()
        {
            var menu = new SettingsMenu(FlipBackSpeed.Slow);
            menu.Toggle();
            Assert.IsTrue(menu.IsOpen);
            Assert.AreEqual(2, menu.Selection);

            menu.Toggle();
            Assert.IsFalse(menu.IsOpen);
        }

        [Test]
        public void Move_StopsAtBothEnds_IncludingThePenaltyRow()
        {
            var menu = new SettingsMenu(FlipBackSpeed.Fast);
            menu.Toggle();
            menu.Move(-1);
            Assert.AreEqual(0, menu.Selection);
            for (int i = 0; i < 10; i++) menu.Move(1);
            Assert.AreEqual(SettingsMenu.PenaltyRow, menu.Selection);
            Assert.AreEqual(3, SettingsMenu.PenaltyRow);
        }

        [Test]
        public void Confirm_OnASpeedRow_SetsTheSpeed()
        {
            var menu = new SettingsMenu();
            menu.Toggle();
            menu.Move(1);
            Assert.AreEqual(FlipBackSpeed.Normal, menu.Speed, "moving alone does not change the speed");
            menu.Confirm();
            Assert.AreEqual(FlipBackSpeed.Slow, menu.Speed);
            Assert.AreEqual(SettingsMenu.Delay(FlipBackSpeed.Slow), menu.FlipBackDelay);
        }

        [Test]
        public void Confirm_OnThePenaltyRow_FlipsThePenalty_AndKeepsTheSpeed()
        {
            var menu = new SettingsMenu();
            menu.Toggle();
            for (int i = 0; i < 10; i++) menu.Move(1);
            menu.Confirm();
            Assert.IsFalse(menu.MissPenalty);
            Assert.AreEqual(FlipBackSpeed.Normal, menu.Speed);
            menu.Confirm();
            Assert.IsTrue(menu.MissPenalty);
        }

        [Test]
        public void SelectAt_SelectsAndConfirms_IgnoringOutOfRange()
        {
            var menu = new SettingsMenu();
            menu.Toggle();
            menu.SelectAt(0);
            Assert.AreEqual(0, menu.Selection);
            Assert.AreEqual(FlipBackSpeed.Fast, menu.Speed);

            menu.SelectAt(3);
            Assert.IsFalse(menu.MissPenalty);

            menu.SelectAt(4);
            menu.SelectAt(-1);
            Assert.AreEqual(FlipBackSpeed.Fast, menu.Speed);
            Assert.IsFalse(menu.MissPenalty);
        }

        [Test]
        public void WhileClosed_MoveConfirmAndSelectDoNothing()
        {
            var menu = new SettingsMenu();
            menu.Move(1);
            menu.Confirm();
            menu.SelectAt(0);
            menu.SelectAt(3);
            Assert.AreEqual(FlipBackSpeed.Normal, menu.Speed);
            Assert.IsTrue(menu.MissPenalty);
            Assert.IsFalse(menu.IsOpen);
        }

        [Test]
        public void ReopeningAfterMovingWithoutConfirm_StartsAtTheConfirmedSpeed()
        {
            var menu = new SettingsMenu();
            menu.Toggle();
            menu.Move(2);
            menu.Toggle();
            menu.Toggle();
            Assert.AreEqual(1, menu.Selection);
        }
    }
}
