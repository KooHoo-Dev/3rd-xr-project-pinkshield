using CardShop.Presentation;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>12-03 PC 팩 결과판 확인: 입력이 없으면 기다리는 중이 아님 (VR · 에디터에서 시점이 잠기지 않게)</summary>
    public class PackResultConfirmTests
    {
        [Test]
        public void NoInputDevices_IsNotPressed()
        {
            Assert.IsFalse(PackResultConfirm.Pressed(null, null));
        }

        [Test]
        public void Waiting_IsFalseByDefault()
        {
            Assert.IsFalse(PackResultConfirm.Waiting);
        }
    }
}
