using CardShop.Customers;
using NUnit.Framework;

namespace CardShop.Tests
{
    /// <summary>BUG-047 (12-03): PC는 스캐너를 놓는 순간 거치대로, VR은 설정한 시간 동안 날아감</summary>
    public class BarcodeScannerReturnTests
    {
        [Test]
        public void Pc_ReturnsImmediately()
        {
            Assert.AreEqual(0f, BarcodeScanner.ReturnSeconds(true, 0.15f));
        }

        [Test]
        public void Vr_KeepsConfiguredTime()
        {
            Assert.AreEqual(0.15f, BarcodeScanner.ReturnSeconds(false, 0.15f));
        }
    }
}
