using System;
using System.Collections.Generic;
using System.Linq;
using Claw.Modules.Eshop;
using System.ComponentModel.DataAnnotations;

namespace Claw.Modules.Eshop.Models
{
    public class ReportManufacturerModel
    {
        #region SearchModel

        [CustomValidation(typeof(SearchModel), "Validate")]
        public class SearchModel
        {
            [Display(Name = "Start date")]
            [Required(ErrorMessage = StringTable.ErrMsgRequiredField)]
            public ODateTime FromDate { get; set; }

            [Display(Name = "End date")]
            public ODateTime ToDate { get; set; }

            public byte Type { get; set; }

            [Display(Name = "Category")]
            [StringLength(8000, ErrorMessage = StringTable.ErrMsgLengthLimit)]
            public string CategoryIds { get; set; }

            [Display(Name = "Manufacturer")]
            [StringLength(8000, ErrorMessage = StringTable.ErrMsgLengthLimit)]
            public string ManufacturerIds { get; set; }

            [Display(Name = "Supplier")]
            [StringLength(8000, ErrorMessage = StringTable.ErrMsgLengthLimit)]
            public string SupplierIds { get; set; }

            [Display(Name = "Customer group")]
            public int? CustGroupId { get; set; }

            [Display(Name = "Department")]
            public int? CashRegisterId { get; set; }

            [Display(Name = "User")]
            public int? UserId { get; set; }

            public List<Tuple<string, object, string>> GetActiveParams(DAL.IDB db)
            {
                return typeof (SearchModel).GetProperties()
                    .Where(x => x.CanWrite)
                    .Select(m =>
                    {
                        var val = m.GetValue(this);
                        switch (m.Name)
                        {
                            case "CategoryIds":
                                val = DAL.CategoryMgr.Get(db, val.SafeChangeType<int?>() ?? 0).SafeProp(z => z.GetRaw().HierOrder(false));
                                break;
                            case "ManufacturerIds":
                                val = Product.DAL.ManufacturerMgr.Get(db, val.SafeChangeType<int?>() ?? 0).SafeProp(z => z.Name);
                                break;
                            case "SupplierIds":
                                val = DAL.SupplierMgr.Get(db, val.SafeChangeType<int?>() ?? 0).SafeProp(z => z.Name);
                                break;
                            case "CustGroupId":
                                val = DAL.CustGroupMgr.Get(db, val.SafeChangeType<int?>() ?? 0).SafeProp(z => z.Name);
                                break;
                            case "CashRegisterId":
                                if (val != null) val = (int?)val == -1 ? StringTable.RptWeb : ((int?)val == 0 ? StringTable.RptCpos : string.Format(StringTable.RptCashRegister, val));
                                break;
                            case "UserId":
                                val = db.DataService.GetObject<Claw.Core.Domain.User>(val.SafeChangeType<int?>() ?? 0).SafeProp(z => z.Username ?? z.FullName);
                                break;
                            case "Type":
                                val = val.ToString() == "0" ? "All".ModLocalize() : typeof(OrderType).LocalizeEnumValue(val.SafeChangeType<byte>());
                                break;
                        }
                        return new Tuple<string, object, string>(m.GetDisplayName(), val, m.Name);
                    })
                    .Where(m => !(m.Item2 ?? "").ToString().IsNullOrEmpty())
                    .ToList();
            }

            #region Validate
            public static ValidationResult Validate(SearchModel obj, ValidationContext cxt)
            {
                if (obj == null) return null;

                foreach (var prop in typeof(SearchModel).GetProperties()
                    .Where(x => x.CanWrite && x.PropertyType == typeof(string)))
                {
                    var val = (string)prop.GetValue(obj);
                    if (val != null) prop.SetValue(obj, val.UrlDecode());
                }

                return null;
            }
            #endregion
        }
        
        #endregion

        [Display(Name = "Supplier id")]
        public int Id { get; set; }

        [Display(Name = "Manufacturer name")]
        public string Name { get; set; }

        [Display(Name = "Income ratio")]
        public OFloat IncomeRatio { get; set; }

        [Display(Name = "Sold quantity")]
        public int Quantity { get; set; }

        public int Orders { get; set; }

        [Display(Name = "Total sales (Incl. VAT)")]
        public OMoney TotalSalesInc { get; set; }

        [Display(Name = "Total sales (Excl. VAT)")]
        public OMoney TotalSalesExc { get; set; }

        [Display(Name = "Total cost (Excl. VAT)")]
        public OMoney TotalCostExc { get; set; }

        public OMoney TotalDiscountExc { get; set; }

        public OMoney TotalDiscountInc { get; set; }

        [Display(Name = "Gross profit")]
        public OMoney GrossProfit
        {
            get { return new OMoney(TotalCostExc == null ? null : TotalSalesExc.Value - TotalCostExc.Value); }
        }

        [Display(Name = "Gross profit ratio")]
        public OFloat GrossProfitRatio
        {
            get { return new OFloat(GrossProfit == null || GrossProfit.Value == null || TotalSalesExc == null || TotalSalesExc.Value == null ? null : (TotalSalesExc == 0 ? 0 : (decimal?)Math.Round(((GrossProfit.Value * 100) / TotalSalesExc.Value) ?? 0m, 2))); }
        }

    }
}