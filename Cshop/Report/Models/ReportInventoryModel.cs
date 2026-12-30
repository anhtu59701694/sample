using System;
using System.Linq;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Claw.Core;
using Claw.Core.DAL;
using Claw.Core.Domain;
using Claw.Modules.Eshop.Controllers.Admin;
using Claw.Modules.Eshop.Domain;
using Claw.Modules.Eshop.DAL;
using System.Web.Mvc;
using AutoMapper;
using System.Web.Helpers;
using System.Web.Script.Serialization;

namespace Claw.Modules.Eshop.Models
{

    public class ReportInventoryModel 
    {
        public enum FilterType
        {
            [Display(Name = "All products")] All = 0,
            [Display(Name = "Products in categories")] Category = 1,
            [Display(Name = "Product id(s)")] ProductId = 2
        }

        #region SearchModel

        [CustomValidation(typeof(SearchModel), "Validate")]
        public class SearchModel
        {
            [Display(Name = "A-assortment")]
            public bool? IsAassortment { get; set; }

            [Display(Name = "A-assortment threshold reached")]
            public bool? AassortmentReach { get; set; }

            [Display(Name = "Include products")]
            public int PFilter { get; set; }

            [Display(Name = "Use commas to seperate multiple product ids")]
            [StringLength(8000, ErrorMessage = StringTable.ErrMsgLengthLimit)]
            public string ProductIds { get; set; }

            [StringLength(8000, ErrorMessage = StringTable.ErrMsgLengthLimit)]
            public string CategoryIds { get; set; }

            public bool? ReportVariant { get; set; }

            [Display(Name = "Nettlager")]
            public bool DropShip { get; set; }

            [Display(Name = "Status")]
            public int? StatusId { get; set; }

            [Display(Name = "Supplier")]
            public int? SupplierId { get; set; }

            [Display(Name = "Manufacturer")]
            public int? ManufacturerId { get; set; }

            [Display(Name = "From")]
            public int? QtyFrom { get; set; }

            [Display(Name = "to")]
            public int? QtyTo { get; set; }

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

                if (!obj.PFilter.InList(FilterType.Category)) obj.CategoryIds = null;
                if (!obj.PFilter.InList(FilterType.ProductId)) obj.ProductIds = null;

                return null;
            }
            #endregion
        }

        #endregion

        [Display(Name = "Produkt id")]
        public int Id { get; set; }
        public int? VariantId { get; set; }

        [Display(Name = "SKU")]
        public string SKU { get; set; }

        [Display(Name = "Navn")]
        public string Name { get; set; }

        [Display(Name = "Innkjøpspris (eks. mva)")]
        public OMoney CostPrice { get; set; }

        [Display(Name = "Listepris (inkl. mva)")]
        public OMoney PriceInc { get; set; }

        [Display(Name = "Ant.")]
        public int? Quantity { get; set; }

        [Display(Name = "Lokalt stk.")]
        public int? Quantity1 { get; set; }

        [Display(Name = "Fjern stk.")]
        public int? Quantity2 { get; set; }

        [Display(Name = "Totalt")]
        public OMoney Total { get; set; }

        [Display(Name = "On webshop")]
        public bool VisibleWeb {  get { return 0 != (Visibility & (byte)VisibilityType.Web); } }
        
        [Display(Name = "On pos")]
        public bool VisiblePos { get { return 0 != (Visibility & (byte)VisibilityType.Pos); } }

        public byte Visibility { get; set; }

        public bool? VariantActive { get; set; }


        [Display(Name = "Plassering")]
        public string Location { get; set; }

        [Display(Name = "Supplier")]
        public string SupplierName { get; set; }

        [Display(Name = "Manufacturer")]
        public string ManufacturerName { get; set; }

        [Display(Name = "Status")]
        public string StatusName { get; set; }

        public int VariantCount { get; set; }

        [Display(Name = "Last change")]
        public string LastQtyLog { get; set; }

        [Display(Name = "A-assortment")]
        public int? AassortmentThreshold { get; set; }
    }
}