using System.Linq;
using System.Reflection;
using System.Web.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Temiang.Avicenna.WebService;

namespace Temiang.Avicenna.Tests.Tilaka
{
    [TestClass]
    public class TilakaWSRegistrationTests
    {
        [TestMethod]
        public void TilakaWS_HasExpectedWebMethods()
        {
            var names = typeof(TilakaWS)
                .GetMethods(BindingFlags.Instance | BindingFlags.Public)
                .Where(m => m.GetCustomAttributes(typeof(WebMethodAttribute), false).Any())
                .Select(m => m.Name)
                .ToList();

            CollectionAssert.Contains(names, "ReconcilePending");
            CollectionAssert.Contains(names, "ReconcileSigning");
            CollectionAssert.Contains(names, "RegisterQuickSignUsers");
            CollectionAssert.Contains(names, "EncryptValue");
        }
    }
}
