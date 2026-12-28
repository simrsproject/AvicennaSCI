using System.Collections.Generic;

namespace Temiang.Avicenna.Common.Tilaka
{
    public class TilakaQuickSignReconcileResult
    {
        public TilakaQuickSignReconcileResult()
        {
            Messages = new List<string>();
        }

        public int Checked { get; set; }
        public int Changed { get; set; }
        public int Failed { get; set; }
        public IList<string> Messages { get; set; }
    }
}
