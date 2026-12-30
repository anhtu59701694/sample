using System;
using System.Text;
using System.Collections.Generic;

namespace Claw.Modules.Eshop.Domain
{
    public partial class MonthlyReport
    {
        public virtual int Id { get; set; }
        public virtual int Type { get; set; }
        public virtual DateTime Date { get; set; }
        public virtual int Year { get; set; }
        public virtual int Month { get; set; }
        public virtual decimal? Value { get; set; }
    }
}
