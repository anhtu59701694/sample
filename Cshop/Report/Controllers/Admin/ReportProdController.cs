using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Mvc;
using System.Web.UI.WebControls;
using AutoMapper;
using Claw.Controls.Attributes;
using Claw.Core.Enumerations;
using Claw.Core.Interfaces;
using Claw.Modules.Eshop.DAL;
using Claw.Modules.Eshop.Domain;
using Claw.Modules.Eshop.Helper;
using Claw.Modules.Eshop.Models;
using Kendo.Mvc.UI;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;

namespace Claw.Modules.Eshop.Controllers.Admin
{
    [ClawAuthorize(AdminPermissionType.Eshop, null)]
    public class ReportProdController : BaseController
    {
        public ReportProdController(IDataService ds) : base(ds) { }

        #region Index

        [ValidateInput(false)]
        public ActionResult Index(string mode, string lang, ReportProdSalesModel.SearchModel searchInfo)
        {
            ViewBag.Settings = GetSettings();
            ViewBag.SearchInfo = searchInfo ?? new ReportProdSalesModel.SearchModel();
            ViewBag.Categories = Mapper.Map<List<Domain.Category>, List<CategoryModel>>(CategoryMgr.GetAllDom(this));

            return ClawView("Admin/ReportProdsIndex.cshtml");
        }

        #endregion

        #region Detail

        //[ValidateInput(false)]
        //public ActionResult Detail(int id, string mode, string lang, ReportProdSalesModel.SearchModel searchInfo)
        //{
        //    ViewBag.Settings = GetSettings();
        //    ViewBag.Product = ProductMgr.Get(this, id);
        //    ViewBag.SearchInfo = searchInfo;

        //    if (ViewBag.Product == null)
        //        return RedirectToAction("Index", new { mode, lang });

        //    return ClawView("Admin/ReportProdsDetail.cshtml");
        //}

        #endregion

        #region EditProduct

        [ValidateInput(false)]
        public ActionResult EditProduct(int id, string mode, string lang)
        {
            return RedirectToAction("Input", "Product", new { id, mode, lang });
        }

        #endregion

        #region List

        [ValidateInput(false)]
        public ActionResult List([DataSourceRequest] DataSourceRequest request, ReportProdSalesModel.SearchModel searchInfo)
        {
            TrimReq(request);

            string sortField = "Quantity";
            var sortDir = SortDirection.Descending;

            GetSortField(request, ref sortField, ref sortDir);

            var items = ListRaw(searchInfo, sortField, sortDir);

            var ret = items.GetPage(request.Page, request.PageSize);

            return JsonEx(new DataSourceResult() { Data = ret, Total = items.Count });
        }

        List<ReportProdSalesModel> ListRaw(ReportProdSalesModel.SearchModel searchInfo, string sortField = "Quantity", SortDirection sortDir = SortDirection.Descending)
        {
            var items = ReportMgr.ReportProd(this, searchInfo.FromDate, searchInfo.ToDate, searchInfo.CategoryIds, searchInfo.ProductIds,
                searchInfo.Type == 0 ? (byte?)null : searchInfo.Type)
                .Select(x => new ReportProdSalesModel()
                {
                    Id = ((Domain.ProductBase)x.Product).Id,
                    SKU = ((Domain.ProductBase)x.Product).CombinedSKU((Domain.VariantBase)x.Variant),
                    Name = (x.OdProdName == null || x.OdProdName == "") ? ((Domain.ProductBase)x.Product).GetName((Domain.VariantBase)x.Variant) : (string)x.OdProdName,
                    SupplierName = ((Domain.ProductBase)x.Product).Supplier.GetName(),
                    ManufacturerName = ((Domain.ProductBase)x.Product).Manufacturer.GetName(),
                    Deleted = ((Domain.ProductBase)x.Product).Deleted,
                    Quantity = ((object)x.SumQty).SafeChangeType<int>(),
                    Customers = ((object)x.Customers).SafeChangeType<int>(),
                    Price = ((ProductBase)x.Product).CombinedSalePrice((VariantBase)x.Variant),
                    CostPrice = ((ProductBase)x.Product).CombinedCostPrice((VariantBase)x.Variant).ToOMoney(true),
                    TotalSales = ((object)x.TotalSales).SafeChangeType<decimal?>().ToOMoney(true),
                    TotalDiscount = ((object)x.TotalDiscount).SafeChangeType<decimal?>().ToOMoney(true),
                    TotalCost = ((object)x.TotalCost).SafeChangeType<decimal?>().ToOMoney(true),
                    TotalCostExcl = ((object)x.TotalCostExcl).SafeChangeType<decimal?>().ToOMoney(true),
                    TotalShippingCost = ((object)x.TotalShippingCost).SafeChangeType<decimal?>().ToOMoney(true),
                    StockQty = x.Variant == null ? ((Domain.ProductBase)x.Product).Quantity : ((Domain.VariantBase)x.Variant).Quantity,
                }).ToList();

            #region Sorting

            var asc = sortDir == SortDirection.Ascending;
            switch (sortField)
            {
                case "SKU":
                    items = (asc ? items.OrderBy(x => x.SKU) : items.OrderByDescending(x => x.SKU)).ToList();
                    break;
                case "SupplierName":
                    items = (asc ? items.OrderBy(x => x.SupplierName) : items.OrderByDescending(x => x.SupplierName)).ToList();
                    break;
                case "ManufacturerName":
                    items = (asc ? items.OrderBy(x => x.ManufacturerName) : items.OrderByDescending(x => x.ManufacturerName)).ToList();
                    break;
                case "Name":
                    items = (asc ? items.OrderBy(x => x.Name) : items.OrderByDescending(x => x.Name)).ToList();
                    break;
                case "Quantity":
                    items = (asc ? items.OrderBy(x => x.Quantity) : items.OrderByDescending(x => x.Quantity)).ToList();
                    break;
                case "Customers":
                    items = (asc ? items.OrderBy(x => x.Customers) : items.OrderByDescending(x => x.Customers)).ToList();
                    break;
                case "TotalCost":
                    items = (asc ? items.OrderBy(x => x.TotalCost) : items.OrderByDescending(x => x.TotalCost)).ToList();
                    break;
                case "TotalSales":
                    items = (asc ? items.OrderBy(x => x.TotalSales) : items.OrderByDescending(x => x.TotalSales)).ToList();
                    break;
                case "Profit":
                    items = (asc ? items.OrderBy(x => x.Profit) : items.OrderByDescending(x => x.Profit)).ToList();
                    break;
                case "StockQty":
                    items = (asc ? items.OrderBy(x => x.StockQty) : items.OrderByDescending(x => x.StockQty)).ToList();
                    break;
                case "Price":
                    items = (asc ? items.OrderBy(x => x.Price) : items.OrderByDescending(x => x.Price)).ToList();
                    break;
                case "CostPrice":
                    items = (asc ? items.OrderBy(x => x.CostPrice) : items.OrderByDescending(x => x.CostPrice)).ToList();
                    break;
                case "TotalShippingCost":
                    items = (asc ? items.OrderBy(x => x.TotalShippingCost) : items.OrderByDescending(x => x.TotalShippingCost)).ToList();
                    break;
                case "TotalDiscount":
                    items = (asc ? items.OrderBy(x => x.TotalDiscount) : items.OrderByDescending(x => x.TotalDiscount)).ToList();
                    break;
            }

            #endregion

            return items;
        }

        #endregion

        #region ListDetail

        //[ValidateInput(false)]
        //public ActionResult ListDetail([DataSourceRequest] DataSourceRequest request, ReportProdSalesModel.SearchModel searchInfo)
        //{
        //    TrimReq(request);

        //    string sortField = "Id";
        //    var sortDir = SortDirection.Descending;

        //    GetSortField(request, ref sortField, ref sortDir);

        //    var asc = sortDir == SortDirection.Ascending;
        //    var items = ListDetailRaw(searchInfo);

        //    #region Sorting

        //    switch (sortField)
        //    {
        //        case "Date":
        //            items = (asc ? items.OrderBy(x => x.Date) : items.OrderByDescending(x => x.Date)).ToList();
        //            break;
        //        case "Quantity":
        //            items = (asc ? items.OrderBy(x => x.Quantity) : items.OrderByDescending(x => x.Quantity)).ToList();
        //            break;
        //        case "TotalCost":
        //            items = (asc ? items.OrderBy(x => x.TotalCost) : items.OrderByDescending(x => x.TotalCost)).ToList();
        //            break;
        //        case "TotalSales":
        //            items = (asc ? items.OrderBy(x => x.TotalSales) : items.OrderByDescending(x => x.TotalSales)).ToList();
        //            break;
        //        case "Profit":
        //            items = (asc ? items.OrderBy(x => x.Profit) : items.OrderByDescending(x => x.Profit)).ToList();
        //            break;
        //    }

        //    #endregion

        //    var ret = items.GetPage(request.Page, request.PageSize);

        //    return JsonEx(new DataSourceResult() { Data = ret, Total = items.Count });
        //}

        //public List<ReportProdSalesDetailModel> ListDetailRaw(ReportProdSalesModel.SearchModel searchInfo)
        //{
        //    var id = GetParam<int>("id");

        //    return ReportMgr.ReportProdDetail(this, searchInfo.FromDate, searchInfo.ToDate, id)
        //        .Select(x => new ReportProdSalesDetailModel()
        //        {
        //            Year = ((object)x.Year).SafeChangeType<int>(),
        //            Month = ((object)x.Month).SafeChangeType<int>(),
        //            Day = ((object)x.Day).SafeChangeType<int>(),
        //            Quantity = ((object)x.SumQty).SafeChangeType<int>(),
        //            TotalSales = ((object)x.TotalSales).SafeChangeType<decimal?>(),
        //            //TotalDiscount = ((object)x.TotalDiscount).SafeChangeType<decimal?>(),
        //            TotalCost = ((object)x.TotalCost).SafeChangeType<decimal?>()
        //        }).ToList();
        //}

        #endregion

        #region Export

        public ActionResult Export(ReportProdSalesModel.SearchModel searchInfo)
        {
            var fileName = "ProductSales-" + DateTime.Now.ToString("ddMMyyyy") + ".xls";
            var list = ListRaw(searchInfo);
            HSSFWorkbook workbook = null;
            ICellStyle numStyle = null;
            ExportHelper.ToExcel(list, ref workbook, string.Format("{0} - {1}, {2}", searchInfo.FromDate, searchInfo.ToDate ?? new ODateTime(DateTime.Now), searchInfo.Type == 0 ? "All".ModLocalize() : typeof(OrderType).LocalizeEnumValue(searchInfo.Type)), list.SafeCount() < 500,
                new[] { "Id", "SKU", "SupplierName", "ManufacturerName", "Name", "StockQty", "Quantity", "Customers", "CostPrice.Value", "Price.Value", "TotalCost.Value", "TotalCostExcl.Value", "TotalSales.Value", "TotalDiscount.Value" },
                null, null, (workbk, sheet, cell) =>
                {
                    if (cell.ColumnIndex < 5) return;
                    if (numStyle == null)
                    {
                        numStyle = workbk.CreateCellStyle();
                        numStyle.BorderLeft = numStyle.BorderRight = numStyle.BorderTop = numStyle.BorderBottom = NPOI.SS.UserModel.BorderStyle.Thin;
                        numStyle.Alignment = HorizontalAlignment.Right;
                    }
                    cell.CellStyle = numStyle;
                    cell.SetCellType(CellType.Numeric);
                });

            using (var output = new MemoryStream())
            {
                workbook.Write(output);
                return File(output.ToArray(), "application/vnd.ms-excel", fileName);
            }
        }

        #endregion

        #region ExportDetail

        //public ActionResult ExportDetail(ReportProdSalesModel.SearchModel searchInfo)
        //{
        //    // add header for date range & product name
        //    var id = GetParam<int>("id");

        //    var fileName = "ProductSalesDetail_" + id + "_" + DateTime.Now.ToString("ddMMyyyy") + ".xls";
        //    var list = ListDetailRaw(searchInfo);
        //    var ret = ToExcel(list, new[] { "Date", "Quantity", "TotalCost", "TotalSales", "TotalDiscount" });

        //    return File(ret, "application/vnd.ms-excel", fileName);
        //}

        #endregion
    }
}