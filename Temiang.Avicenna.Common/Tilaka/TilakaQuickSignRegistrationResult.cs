using System.Collections.Generic;

namespace Temiang.Avicenna.Common.Tilaka
{
    public class TilakaQuickSignRegistrationResult
    {
        public TilakaQuickSignRegistrationResult()
        {
            Messages = new List<string>();
        }

        public int Checked { get; set; }
        public int Registered { get; set; }
        public int Failed { get; set; }
        public IList<string> Messages { get; set; }
    }
}
