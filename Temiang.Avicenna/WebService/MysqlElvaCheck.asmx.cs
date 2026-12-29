using System.Web.Services;
using Temiang.Avicenna.Common.Worklist.RSBK;

namespace Temiang.Avicenna.WebService
{
    [WebService(Namespace = "http://tempuri.org/")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [System.ComponentModel.ToolboxItem(false)]
    public class MysqlElvaCheck : System.Web.Services.WebService
    {
        [WebMethod]
        public bool CheckConnection()
        {
            return new Service().CheckConnection();
        }
    }
}
