using NUnit.Framework;

namespace MemoryMatch.Core.Tests
{
    // FR-005 → M2
    public class CursorTests
    {
        [Test]
        public void StartsAtTopLeft()
        {
            Assert.AreEqual(0, new Cursor().Index);
        }

        [Test]
        public void MoveTo_JumpsToIndex_AndIgnoresOutOfRange()
        {
            var cursor = new Cursor();
            cursor.MoveTo(27);
            Assert.AreEqual(27, cursor.Index);
            cursor.MoveTo(-1);
            cursor.MoveTo(Board.CardCount);
            Assert.AreEqual(27, cursor.Index);
        }

        [Test]
        public void MovesRightAndDown_RowMajor()
        {
            var cursor = new Cursor();
            cursor.Move(1, 0);
            Assert.AreEqual(1, cursor.Index);
            cursor.Move(0, 1);
            Assert.AreEqual(14, cursor.Index);
        }

        [Test]
        public void DoesNotLeaveBoard_AtTopLeftEdge()
        {
            var cursor = new Cursor();
            cursor.Move(-1, 0);
            cursor.Move(0, -1);
            Assert.AreEqual(0, cursor.Index);
        }

        [Test]
        public void DoesNotWrap_AtRightAndBottomEdge_Of13x4Board()
        {
            var cursor = new Cursor();
            for (int i = 0; i < 20; i++)
            {
                cursor.Move(1, 0);
                cursor.Move(0, 1);
            }
            Assert.AreEqual(51, cursor.Index);
        }

        [Test]
        public void Reset_ReturnsToTopLeft()
        {
            var cursor = new Cursor();
            cursor.Move(1, 1);
            cursor.Reset();
            Assert.AreEqual(0, cursor.Index);
        }
    }
}
