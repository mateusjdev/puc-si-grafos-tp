using Microsoft.VisualStudio.TestTools.UnitTesting;
using Calculon.Core;

namespace Calculon.Core.Tests
{
    [TestClass()]
    public class VerticeTests
    {
        [TestMethod()]
        public void VerticeTest()
        {
            long id = 1;
            double latitude = -19.8594055;
            double longitude = -43.9189307;

            var vertice = new Vertice(id, latitude, longitude);

            Assert.AreEqual(id, vertice.Id);
            Assert.AreEqual(latitude, vertice.Latitude);
            Assert.AreEqual(longitude, vertice.Longitude);
        }
    }
}
