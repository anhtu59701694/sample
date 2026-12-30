using System;
using System.Collections.Generic;

namespace Claw.Modules.Eshop.Domain
{
    public partial class OrderRpt : Tuple<OrderRptVat, OrderRptPay>
    {
        public virtual int Id { get; set; }
        public virtual byte Type { get; set; }
        public virtual DateTime ReportDate { get; set; }
        public virtual int ReportYear { get; set; }
        public virtual int ReportMonth { get; set; }
        public virtual int ReportDay { get; set; }
        public virtual int? Credited { get; set; }
        public virtual int? CashRegisterId { get; set; }
        public virtual decimal GiftcardSales { get; set; }
        public virtual decimal OrderTotalExcl { get; set; }
        public virtual decimal VatTotal { get; set; }
        public virtual string CardType { get; set; }
        public virtual decimal? CardAmount { get; set; }
        public virtual DateTime Timestamp { get; set; }
        public virtual Order Order { get; set; }
        public virtual IList<OrderRptVat> OrderRptVats
        {
            get { return Get(ref _list0); }
            set { _list0 = value; }
        }
        public virtual IList<OrderRptPay> OrderRptPays
        {
            get { return Get(ref _list1); }
            set { _list1 = value; }
        }
    }

    public class OrderRptVat
    {
        public virtual int Id { get; set; }
        public virtual OrderRpt OrderRpt { get; set; }
        public virtual decimal Vat { get; set; }
        public virtual decimal Total { get; set; }
        public virtual decimal? ShippingCost { get; set; }
        public virtual decimal? PaymentCost { get; set; }
    }

    public class OrderRptPay
    {
        public virtual int Id { get; set; }
        public virtual OrderRpt OrderRpt { get; set; }
        public virtual PaymentMethod PaymentMethod { get; set; }
        public virtual decimal Total { get; set; }
        public virtual decimal GiftcardSales { get; set; }
    }
}