using System;

namespace Claw.Modules.Eshop.Domain
{
    public class ReportGiftCard
    {
        public virtual int Id { get; set; }
        public virtual int? CustomerId { get; set; }
        public virtual string Name { get; set; }
        public virtual string Code { get; set; }
        public virtual string BarCode { get; set; }
        public virtual decimal Amount { get; set; }
        public virtual decimal Balance { get; set; }
        public virtual DateTime IssuedDate { get; set; }
        public virtual DateTime? ExpiredDate { get; set; }
        public virtual DateTime ModifiedDate { get; set; }
        public virtual bool Active { get; set; }

        public virtual string CustomerPhone { get; set; }
        public virtual string CustomerName { get; set; }
        public virtual bool? CreditNote { get; set; }
        public virtual int? OrderDetailId { get; set; }
        public int? OrderId { get; set; }

        public string OrderPaymentName { get; set; }

        public int? Credited { get; set; }
    }
}