using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace Claw.Modules.Eshop.Models
{
    [CustomValidation(typeof(ReportInventorySearchModel), "Validate")]
    public class ReportInventorySearchModel
    {
        [Display(Name = "Report type")]
        public bool ReportVariant { get; set; }

        [StringLength(400, ErrorMessage = StringTable.ErrMsgLengthLimit)]
        [Display(Name = "Name or product information")]
        public string ProductName { get; set; }

        [Display(Name = "Search product information")]
        public bool SearchInformation { get; set; }

        [Display(Name = "Category")]
        public int? CategoryId { get; set; }

        [Display(Name = "Manufacturer")]
        public int? ManufacturerId { get; set; }

        [Display(Name = "Visible on web")]
        public bool? VisibilityWeb { get; set; }

        [Display(Name = "Status")]
        public int? Status { get; set; }

        #region Validate
        public static ValidationResult Validate(ReportInventorySearchModel obj, ValidationContext cxt)
        {
            if (obj == null) return null;

            foreach (var prop in typeof(ReportInventorySearchModel).GetProperties()
                .Where(x => x.CanWrite && x.PropertyType == typeof(string)))
            {
                var val = (string)prop.GetValue(obj);
                if (val != null) prop.SetValue(obj, val.UrlDecode());
            }

            return null;
        }
        #endregion
    }
}