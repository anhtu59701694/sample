using Claw.Modules.Eshop;
using System;
using System.Linq;
using System.ComponentModel.DataAnnotations;
using NHibernate.Mapping;

namespace Claw.Modules.Eshop.Models
{
    public class ReportCustModel
    {
        public enum FilterType
        {
            [Display(Name = "None")]
            All = 0,
            [Display(Name = "Products in categories")]
            Category = 1,
            [Display(Name = "Product id(s)")]
            ProductId = 2,
            [Display(Name = "Groups")]
            Group = 3
        }

        #region SearchModel

        [CustomValidation(typeof(SearchModel), "Validate")]
        public class SearchModel
        {
            public SearchModel()
            {
                PFilter = (int)FilterType.All;
            }

            [Display(Name = "Start date")]
            public ODateTime FromDate { get; set; }

            [Display(Name = "End date")]
            public ODateTime ToDate { get; set; }

            [Display(Name = "Filter")]
            public int PFilter { get; set; }

            [StringLength(8000, ErrorMessage = StringTable.ErrMsgLengthLimit)]
            [Display(Name = "Groups")]
            public string GroupIds { get; set; }

            [Display(Name = "Use commas to seperate multiple product ids")]
            [StringLength(8000, ErrorMessage = StringTable.ErrMsgLengthLimit)]
            public string ProductIds { get; set; }

            [StringLength(8000, ErrorMessage = StringTable.ErrMsgLengthLimit)]
            public string CategoryIds { get; set; }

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

                if (!obj.PFilter.InList(FilterType.Group)) obj.GroupIds = null;
                if (!obj.PFilter.InList(FilterType.Category)) obj.CategoryIds = null;
                if (!obj.PFilter.InList(FilterType.ProductId)) obj.ProductIds = null;

                return null;
            }
            #endregion
        }

        #endregion

        [Display(Name = "Customer id")]
        public int Id { get; set; }

        [Display(Name = "Registered date")]
        public ODateTime CreatedDate { get; set; }

        [Display(Name = "Customer name")]
        public string Name { get; set; }

        [Display(Name = "Company")]
        public string CompanyInfo { get; set; }

        [Display(Name = "Delivery address")]
        public string DeliverAddress { get; set; }

        [Display(Name = "Billing address")]
        public string BillingAddress { get; set; }

        [Display(Name = "Customer Email")]
        public string Email { get; set; }

        [Display(Name = "Canceled count")]
        public int CanceledCount { get; set; }

        [Display(Name = "New count")]
        public int NewCount { get; set; }

        [Display(Name = "Sent count")]
        public int SentCount { get; set; }

        [Display(Name = "Credit count")]
        public int CreditCount { get; set; }

        [Display(Name = "Total sales")]
        public OMoney TotalSales { get; set; }

    }
}