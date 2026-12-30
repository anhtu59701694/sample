using System;
using System.Collections.Generic;

namespace Claw.Modules.Eshop.Domain
{
    public partial class MobiAppReport
    {
        public virtual int Id { get; set; }
        public virtual DateTime DateMin { get; set; }
        public virtual DateTime? DateMax { get; set; }
        public virtual int? Year { get; set; }
        public virtual int? Month { get; set; }
        public virtual string Type { get; set; }
        public virtual decimal? Value { get; set; }
        public virtual DateTime Timestamp { get; set; }
        public virtual int? RefId { get; set; }
    }
}