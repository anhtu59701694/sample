using AutoMapper;
using Claw.Core.Logs;
using Claw.Modules.Eshop.Domain;
using Claw.Modules.Eshop.Domain.Interfaces;
using Claw.Modules.Eshop.Models;
using Claw.Modules.Eshop.Report;
using Newtonsoft.Json;
using NHibernate.Exceptions;
using NHibernate.Util;
using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Linq;
using System.Runtime.Remoting.Messaging;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI.WebControls;

namespace Claw.Modules.Eshop.DAL
{
    public class ReportMgr : BaseMgr
    {
        public static Func<IDB, List<System.Tuple<int, string>>> FuncCashRegister; 
 
        #region ReportMgr

        static ReportMgr()
        {
            var func = typeof (Helper.QParam).GetMethod("AddTrivialArgs");
            if (func != null)
                func.Invoke(null, new object[]
                {
                    new[]
                    {
                        "PFilter", "ProductIds", "CategoryIds", "FromDate.Value", "ToDate.Value", "AnyGroup", "groupids", "recur", "incprevyear", "incneworder", "chart"
                    }
                });

            new OrderJobMgr();

            Mapper.CreateMap<ZReport, ZReportModel>()
                .ForMember(m => m.TotalExc, conf => conf.MapFrom(m => (m.TotalExc - m.TotalSellGiftcard).ToOMoney(true)))
                .ForMember(m => m.TotalVAT, conf => conf.MapFrom(m => m.TotalVAT.ToOMoney(true)))
                .ForMember(m => m.TotalInc, conf => conf.MapFrom(m => (m.TotalInc - m.TotalSellGiftcard).ToOMoney(true)))
                .ForMember(m => m.TotalExcFaktura, conf => conf.MapFrom(m => m.TotalExcFaktura.ToOMoney(true)))
                .ForMember(m => m.TotalVATFaktura, conf => conf.MapFrom(m => m.TotalVATFaktura.ToOMoney(true)))
                .ForMember(m => m.TotalIncFaktura, conf => conf.MapFrom(m => m.TotalIncFaktura.ToOMoney(true)))
                .ForMember(m => m.TotalExcGiftcard, conf => conf.MapFrom(m => m.TotalExcGiftcard.ToOMoney(true)))
                .ForMember(m => m.TotalVATGiftcard, conf => conf.MapFrom(m => m.TotalVATGiftcard.ToOMoney(true)))
                .ForMember(m => m.TotalIncGiftcard, conf => conf.MapFrom(m => m.TotalIncGiftcard.ToOMoney(true)))
                .ForMember(m => m.TotalExcCreditcard, conf => conf.MapFrom(m => m.TotalExcCreditcard.ToOMoney(true)))
                .ForMember(m => m.TotalVATCreditcard, conf => conf.MapFrom(m => m.TotalVATCreditcard.ToOMoney(true)))
                .ForMember(m => m.TotalIncCreditcard, conf => conf.MapFrom(m => m.TotalIncCreditcard.ToOMoney(true)))
                .ForMember(m => m.TotalExcCash, conf => conf.MapFrom(m => m.TotalExcCash.ToOMoney(true)))
                .ForMember(m => m.TotalVATCash, conf => conf.MapFrom(m => m.TotalVATCash.ToOMoney(true)))
                .ForMember(m => m.TotalIncCash, conf => conf.MapFrom(m => m.TotalIncCash.ToOMoney(true)))
                .ForMember(m => m.TotalRoundingUp, conf => conf.MapFrom(m => m.TotalRoundingUp.ToOMoney(true)))
                .ForMember(m => m.TotalRemit, conf => conf.MapFrom(m => m.TotalRemit.ToOMoney(true)))
                .ForMember(m => m.TotalSellGiftcard, conf => conf.MapFrom(m => m.TotalSellGiftcard.ToOMoney(true)))
                .ForMember(m => m.TotalPaidByRemit, conf => conf.MapFrom(m => m.TotalPaidByRemit.ToOMoney(true)))
                .ForMember(m => m.TotalCashSale, conf => conf.MapFrom(m => m.TotalCashSale.ToOMoney(true)))
                .ForMember(m => m.TotalCashPetty, conf => conf.MapFrom(m => m.TotalCashPetty.ToOMoney(true)))
                .ForMember(m => m.TotalCashSlip, conf => conf.MapFrom(m => m.TotalCashSlip.ToOMoney(true)))
                .ForMember(m => m.StartCashHolding, conf => conf.MapFrom(m => m.StartCashHolding.ToOMoney(true)))
                .ForMember(m => m.ExpectedCashHoldingTotal, conf => conf.MapFrom(m => m.ExpectedCashHoldingTotal.ToOMoney(true)))
                .ForMember(m => m.ActualCashHoldingTotal, conf => conf.MapFrom(m => m.ActualCashHoldingTotal.ToOMoney(true)))
                .ForMember(m => m.ShopId, conf => conf.MapFrom(m => m.Shop.Id))
                .ForMember(m => m.ShopName, conf => conf.MapFrom(m => m.Shop.Data.ShopName))
                .ForMember(m => m.ShopAddress, conf => conf.MapFrom(m => m.Shop.Data.ShopAddress))
                .ForMember(m => m.ShopWeb, conf => conf.MapFrom(m => m.Shop.Data.ShopWeb))
                .ForMember(m => m.OrgNum, conf => conf.MapFrom(m => m.Shop.Data.OrgNumber));
            Mapper.CreateMap<ZReportDetail, ZReportDetailModel>();

            Mapper.CreateMap<RecurOrder, ReportRecurOrderModel>()
                .ForMember(m => m.Raw, conf => conf.MapFrom(m => m))
                .ForMember(m => m.NextRunning, conf => conf.MapFrom(m => m.GetNextRunning().ToODateTime()))
                .ForMember(m => m.ToDate, conf => conf.MapFrom(m => m.ToDate.ToODateTime()))
                .ForMember(m => m.LastRunTime, conf => conf.MapFrom(m => m.LastRunTime.ToODateTime()));

            Mapper.CreateMap<Domain.ReportGiftCard, ReportGiftCardModel>()
                .ForMember(m => m.Raw, conf => conf.MapFrom(m => m));
        }

        #endregion

        #region ReportProd

        public static List<dynamic> ReportProd(IDB db, DateTime? fromDate, DateTime? toDate, string categoryIds, string productIds, byte? type = null)
        {
            if (fromDate == null) return new List<dynamic>();

            int iVal;
            if (categoryIds != null)
                categoryIds = categoryIds.Split(new[] {',', ';'}).Where(x => int.TryParse(x, out iVal)).ToString(",");

            if (productIds != null)
                productIds = productIds.Split(new[] { ',', ';' }).Where(x => int.TryParse(x, out iVal)).ToString(",");

            //(TotalDiscountFE - TotalDiscountREST + TotalCouponFE - TotalCouponREST) / (OrderTotalFE - OrderTotalREST)
            //(ord.TotalDiscount + ord.TotalCoupon) / ord.OrderTotal

            var hasCurrency = typeof(Domain.Order).GetProperty("Currency") != null;

            var hSql = string.Format(@"
            select  odetails.Product.Id,odetails.Variant.Id,sum(odetails.Quantity),
                    sum(odetails.Quantity*case when ord.OrderStatus = {4} then odetails.PriceAdm*(1+odetails.Vat) else odetails.PriceInc end {{0}}),
                    sum(odetails.Quantity*
                            case when ord.OrderStatus = {4} 
                                then (odetails.PriceAdm - odetails.Price)*(1 + odetails.Vat) 
                                else odetails.CouponValue + odetails.DiscountValue +
                                        case when ord.OrderTotal = ord.ItemDiscountTotal + (case when ord.Coupon.Id is null then ord.TotalCoupon else 0.0 end) 
                                        then 0.0 
                                        else (odetails.PriceInc - odetails.CouponValue - odetails.DiscountValue)
                                            *(ord.TotalDiscount - ord.ItemDiscountTotal + (case when ord.Coupon.Id is null then 0.0 else ord.TotalCoupon end))
                                            /(ord.OrderTotal - ord.ItemDiscountTotal - (case when ord.Coupon.Id is null then ord.TotalCoupon else 0.0 end)) 
                                        end
                            end {{0}}),
                    sum(odetails.Quantity*isnull(odetails.CostPriceInc,odetails.Product.CostPrice*(1+odetails.Vat))),  
                    sum(odetails.Quantity*
                            case when ord.OrderTotal = ord.ItemDiscountTotal + (case when ord.Coupon.Id is null then ord.TotalCoupon else 0.0 end) 
                            then 0.0 
                            else (odetails.PriceInc - odetails.CouponValue - odetails.DiscountValue) * ord.ShippingCost
                                /(ord.OrderTotal - ord.ItemDiscountTotal - (case when ord.Coupon.Id is null then ord.TotalCoupon else 0.0 end)) 
                            end {{0}}), 
                    sum(odetails.Quantity*isnull(odetails.CostPrice, odetails.Product.CostPrice)),
                    count(distinct ord.Customer.Id) {6}  
            from {0} as ord join ord.OrderDetails as odetails {1} 
            where ord.ReportDate >= '{2:yyyy-MM-dd}' and ord.OrderStatus in ({3},{4},{5}) and odetails.GC2reditNote is null ", typeof(Domain.Order).FullName, "",
                 fromDate, (byte)OrderStatus.Sent, (byte)OrderStatus.Credit, (byte)OrderStatus.PayBeforeDelivery, productIds == "1" ? ", odetails.ProductName " : ", '' ");

            if (toDate != null)
                hSql += string.Format(" and ord.ReportDate < '{0:yyyy-MM-dd}' ", toDate.Value.AddDays(1).Date);

            if (!productIds.IsNullOrEmpty())
                hSql += string.Format(" and odetails.Product.Id in ({0})", productIds);

            if (!categoryIds.IsNullOrEmpty())
            {
                var subcates = new List<Category>();
                var cates = GetList<Category>(db, string.Format("from {0} as cate where cate.Id in ({1})", typeof(Category).FullName, categoryIds));
                cates.Action(x => x.GetDescendants(subcates));
                subcates.AddRange(cates);
                hSql += string.Format(@" and odetails.Product.Id in (
                    select catPro.Product.Id from {0} as catPro where catPro.Category.Id in ({1})
                )", typeof(Domain.CategoryProduct).FullName, subcates.Count == 0 ? "0" : subcates.Select(x => x.Id).ToString(","));
            }

            if (type != null)
                hSql += string.Format(" and ord.Type = {0}", type);

            hSql += " group by odetails.Product.Id, odetails.Variant.Id " + (productIds == "1" ? ", odetails.ProductName " : "");

            var ret = GetList<object[]>(db, string.Format(hSql, hasCurrency ? "/isnull(ord.ExchangeRate,1)" : ""))
                .Select(arr => new { Key = arr[0], KeyV = arr[1], SumQty = arr[2], TotalSales = arr[3], TotalDiscount = arr[4], TotalCost = arr[5], TotalShippingCost = arr[6], TotalCostExcl = arr[7], Customers = arr[8], OdProdName = arr[9] })
                .Where(p => Convert.ToInt16(p.SumQty) != 0 || (p.TotalSales.SafeChangeType<decimal?>() ?? 0) != 0).ToList();

            var ids = ret.Select(x => (int)Convert.ChangeType(x.Key, typeof(int))).Distinct().ToList();
            var lst = db.DataService.GetList<Domain.ProductBase>(ids) ?? new List<Domain.ProductBase>();
            var idsV = ret.Where(x => x.KeyV != null).Select(x => (int) Convert.ChangeType(x.KeyV, typeof (int))).ToList();
            var lstV = db.DataService.GetList<Domain.VariantBase>(idsV) ?? new List<Domain.VariantBase>();

            return ret.Join(lst, r => r.Key, p => p.Id, (r, p) => new
            {
                Product = p,
                Variant = Product.DAL.VariantMgr.GetDom(db, r.KeyV.SafeChangeType<int?>() ?? 0),
                r.OdProdName,
                r.Key,
                r.SumQty,
                r.Customers,
                r.TotalSales,
                r.TotalCost,
                r.TotalCostExcl,
                r.TotalDiscount,
                r.TotalShippingCost,
            }.ToExpando()).Cast<dynamic>().ToList();
        }

        #endregion

        #region ReportProdDetail

        public static List<dynamic> ReportProdDetail(IDB db, DateTime? fromDate, DateTime? toDate, int productId)
        {
            if (fromDate == null) return new List<dynamic>();

            var hasCurrency = typeof(Domain.Order).GetProperty("Currency") != null;

            var hSql = string.Format(@"
            select  year(ord.ReportDate),month(ord.ReportDate),day(ord.ReportDate),sum(odetails.Quantity),
                    sum(odetails.Quantity*case when ord.OrderStatus={3} then odetails.PriceAdm*(1+odetails.Vat) else odetails.PriceInc end {{0}}),
                    sum(odetails.Quantity*isnull(odetails.CostPriceInc,odetails.Product.CostPrice*(1+odetails.Vat)))
            from {0} as ord join ord.OrderDetails as odetails 
            where ord.ReportDate >= '{1:yyyy-MM-dd}' and ord.OrderStatus in ({2},{3}) and odetails.GC2reditNote is null ", 
                typeof(Domain.Order).FullName, fromDate, (byte)OrderStatus.Sent, (byte)OrderStatus.Credit);

            if (toDate != null)
                hSql += string.Format(" and ord.ReportDate < '{0:yyyy-MM-dd}' ", toDate.Value.AddDays(1).Date);

            hSql += " and odetails.Product.Id = " + productId;

            hSql += " group by year(ord.ReportDate),month(ord.ReportDate),day(ord.ReportDate) ";

            return GetList<object[]>(db, string.Format(hSql, hasCurrency ? "/isnull(ord.ExchangeRate,1)" : ""))
                .Select(arr => new
                {
                    Year = arr[0],
                    Month = arr[1],
                    Day = arr[2],
                    SumQty = arr[3],
                    TotalSales = arr[4],
                    TotalCost = arr[5]
                }.ToExpando()).Cast<dynamic>().ToList();
        }

        #endregion

        #region ReportSalesMatch

        public static List<ReportProdMatchModel> ReportSalesMatch(IDB db, int? month, int? categoryId, int? supplierId, int? manufacturerId)
        {
            if ((month ?? 0) < 1) return new List<ReportProdMatchModel>();

            int iVal;

            DateTime fromDate = new DateTime(DateTime.Now.Year - 3, month ?? 0, 1), toDate = DateTime.Now;

            var hSql = string.Format(@"
            select odetails.Product.Id, odetails.Variant.Id, sum(odetails.Quantity), year(ord.ReportDate)  
            from {0} as ord join ord.OrderDetails as odetails {6} 
            where ord.ReportDate >= '{2:yyyy-MM-dd}'
            and month(ord.ReportDate) = {1} 
            and ord.OrderStatus in ({3}, {4}, {5}) 
            and odetails.GC2reditNote is null ", typeof(Domain.Order).FullName, month,
                 fromDate, (byte)OrderStatus.Sent, (byte)OrderStatus.Credit, (byte)OrderStatus.PayBeforeDelivery,
                 supplierId != 0 || manufacturerId != 0 ? " join odetails.Product as prod " : "");

            //if (toDate != null)
            //    hSql += string.Format(" and ord.ReportDate < '{0:yyyy-MM-dd}' ", toDate.AddDays(1).Date);

            if (supplierId != null)
                hSql += " and prod.Supplier.Id = " + supplierId;

            if (manufacturerId != null)
                hSql += " and prod.Manufacturer.Id = " + manufacturerId;

            if (categoryId != null)
            {
                var subcates = new List<Category>();
                var cates = GetList<Category>(db, string.Format("from {0} as cate where cate.Id in ({1})", typeof(Category).FullName, categoryId));
                cates.Action(x => x.GetDescendants(subcates));
                subcates.AddRange(cates);
                hSql += string.Format(@" and odetails.Product.Id in (
                    select catPro.Product.Id from {0} as catPro where catPro.Category.Id in ({1})
                )", typeof(CategoryProduct).FullName, subcates.Count == 0 ? "0" : subcates.Select(x => x.Id).ToString(","));
            }

            hSql += " group by odetails.Product.Id, odetails.Variant.Id, year(ord.ReportDate) ";

            var ret = GetList<object[]>(db, hSql)
                .Select(arr => new
                {
                    Key = arr[0].SafeChangeType<int>(),
                    KeyV = arr[1].SafeChangeType<int?>(),
                    SumQty = arr[2].SafeChangeType<int>(),
                    Year = arr[3].SafeChangeType<int>(),
                    KeyG = $"{arr[0]}:{arr[1]}"
                }).GroupBy(m => m.KeyG, (k, items) => 
                {
                    var lst2 = items.ToList();
                    var itm2 = lst2[0];
                    return new { itm2.Key, itm2.KeyV, itm2.SumQty, Years = lst2.Select(z => new { z.Year, z.SumQty }).ToList() };
                }).ToList();

            var stime = DateTime.Now;
            var ids = ret.Select(x => (int)Convert.ChangeType(x.Key, typeof(int))).Distinct().ToList();
            var lst = db.DataService.GetList<ProductBase>(ids) ?? new List<ProductBase>();
            var idsV = ret.Where(x => x.KeyV != null).Select(x => (int)Convert.ChangeType(x.KeyV, typeof(int))).ToList();
            var lstV = db.DataService.GetList<VariantBase>(idsV) ?? new List<VariantBase>();
            int year0 = stime.Year, year1 = stime.Year - 1, year2 = stime.Year - 2, year3 = stime.Year - 3;

            return ret.Join(lst, r => r.Key, p => p.Id, (r, p) => new
            {
                Product = p, Variant = Product.DAL.VariantMgr.GetDom(db, r.KeyV.SafeChangeType<int?>() ?? 0),
                r.Key, r.Years
            }).Select(x => new ReportProdMatchModel()
            {
                Id = x.Product.Id,
                SKU = x.Product.CombinedSKU(x.Variant),
                Name = x.Product.GetName(x.Variant),
                SupplierName = x.Product.Supplier.GetName(),
                ManufacturerName = x.Product.Manufacturer.GetName(),
                Deleted = x.Product.Deleted,
                StockQty = x.Variant == null ? x.Product.Quantity : x.Variant.Quantity,
                Quantity0 = x.Years.FirstOrDefault(w => w.Year == year0).SafeProp(w => w.SumQty),
                Quantity1 = x.Years.FirstOrDefault(w => w.Year == year1).SafeProp(w => w.SumQty),
                Quantity2 = x.Years.FirstOrDefault(w => w.Year == year2).SafeProp(w => w.SumQty),
                Quantity3 = x.Years.FirstOrDefault(w => w.Year == year3).SafeProp(w => w.SumQty),
            }).ToList();
        }

        #endregion

        #region ReportSales

        public static List<dynamic> ReportSales(IDB db, DateTime? fromDate, DateTime? toDate, byte? type = null,
            bool incNewOrder = false)
        {
            var stype = (sbyte?)type;
            
            if (fromDate == null) return new List<dynamic>();
            //fromDate = new DateTime(fromDate.Year, fromDate.Month, 1);

            if (toDate != null) toDate = toDate.Value.AddDays(1);// new DateTime(toDate.Value.Year, toDate.Value.Month, 1).AddMonths(1);

            var hasCurrency = typeof(Domain.Order).GetProperty("Currency") != null;
            var hSql = stype == null || stype > 0 
                ? string.Format(@"
                    select  year(ord.ReportDate), month(ord.ReportDate), 
                            sum(case when ord.OrderStatus in ({3}) then 1 else 0 end),
                            sum(case when ord.OrderStatus in ({2}) then 1 else 0 end), 
                            sum(case when ord.OrderStatus in ({5}) then 1 else 0 end),   
                            sum(case when ord.OrderStatus in ({4}) then 1 else 0 end),
                            sum(case when ord.OrderStatus in ({2},{7}) then ord.OrderTotal - ord.TotalCoupon - ord.TotalDiscount + ord.ShippingCost + ord.PaymentCost - ord.GiftCardSales else (case when ord.OrderStatus = {4} then ord.OrderTotal else 0 end) end {{0}}),  
                            sum(case when recur.Id is null and ord.OrderStatus not in ({4},{5}) then 1 else 0 end),
                            sum(case when recur.Id is not null and ord.OrderStatus not in ({4},{5}) then 1 else 0 end), 
                            sum(case when recur.Order.Id = ord.Id and ord.OrderStatus not in ({4},{5}) then 1 else 0 end),
                            sum(case when recur.Id is null and ord.OrderStatus in ({2},{7}) then ord.OrderTotal - ord.TotalCoupon - ord.TotalDiscount + ord.ShippingCost + ord.PaymentCost - ord.GiftCardSales else (case when recur.Id is null and ord.OrderStatus = {4} then ord.OrderTotal else 0 end) end {{0}}),  
                            sum(case when recur.Id is not null and ord.OrderStatus in ({2},{7}) then ord.OrderTotal - ord.TotalCoupon - ord.TotalDiscount + ord.ShippingCost + ord.PaymentCost - ord.GiftCardSales else (case when recur.Id is not null and ord.OrderStatus = {4} then ord.OrderTotal else 0 end) end {{0}}),  
                            sum(case when recur.Order.Id = ord.Id and ord.OrderStatus in ({2},{7}) then ord.OrderTotal - ord.TotalCoupon - ord.TotalDiscount + ord.ShippingCost + ord.PaymentCost - ord.GiftCardSales else (case when recur.Order.Id = ord.Credited and ord.OrderStatus = {4} then ord.OrderTotal else 0 end) end {{0}})  
                    from {0} as ord left join ord.Recurring as recur
                    where ord.ReportDate >= '{1:yyyy-MM-dd}' and ord.OrderStatus in ({2},{3},{4},{5},{7}) {6} ", typeof(Domain.Order).FullName, fromDate,
                        (byte)OrderStatus.Sent, (byte)OrderStatus.Cancelled, (byte)OrderStatus.Credit, (byte)OrderStatus.PaymentWaiting, type != null ? (" and ord.Type = " + type) : "", incNewOrder? (byte)OrderStatus.New : 0)
                : string.Format(@"
                    select  year(ord.ReportDate), month(ord.ReportDate), 
                            0, 0, 0, 0,
                            sum(case when ord.OrderStatus in ({2}, {4}, {7}) then isnull(odetails.CostPrice, isnull(vari.CostPrice, prod.CostPrice)) * (1 + odetails.Vat) * odetails.Quantity else 0 end {{0}}), 
                            0,
                            0, 
                            0,
                            0,  
                            0,  
                            0 
                    from {0} as ord join ord.OrderDetails as odetails 
                        join odetails.Product as prod  
                        left join odetails.Variant as vari
                    where ord.ReportDate >= '{1:yyyy-MM-dd}' and ord.OrderStatus in ({2},{3},{4},{5},{7}) {6} ", typeof(Domain.Order).FullName, fromDate,
                        (byte)OrderStatus.Sent, (byte)OrderStatus.Cancelled, (byte)OrderStatus.Credit, (byte)OrderStatus.PaymentWaiting, stype == 0 ? "": (" and ord.Type = " + Math.Abs(stype ?? 0)), incNewOrder ? (byte)OrderStatus.New : 0);

            if (toDate != null)
                hSql += string.Format(" and ord.ReportDate < '{0:yyyy-MM-dd}' ", toDate.Value.Date);

            hSql += " group by year(ord.ReportDate), month(ord.ReportDate) ";
            
            return GetList<object[]>(db, string.Format(hSql, hasCurrency ? "/isnull(ord.ExchangeRate,1)" : ""))
                .Select(arr => new
                {
                    Year = arr[0],
                    Month = arr[1],
                    CanceledCount = arr[2].SafeChangeType<int?>() ?? 0,
                    SentCount = arr[3].SafeChangeType<int?>() ?? 0,
                    IncompletedCount = arr[4].SafeChangeType<int?>() ?? 0,
                    CreditCount = arr[5].SafeChangeType<int?>() ?? 0,
                    TotalSales = arr[6].SafeChangeType<decimal?>() ?? 0,
                    OrdersNonRecur = arr[7].SafeChangeType<int?>() ?? 0,
                    OrdersRecurring = arr[8].SafeChangeType<int?>() ?? 0,
                    OrdersRecurNew = arr[9].SafeChangeType<int?>() ?? 0,
                    TotalSalesNonRecur = arr[10].SafeChangeType<decimal?>() ?? 0,
                    TotalSalesRecurring = arr[11].SafeChangeType<decimal?>() ?? 0,
                    TotalSalesRecurNew = arr[12].SafeChangeType<decimal?>() ?? 0,
                })
                .Where(p => p.CanceledCount + p.SentCount + p.IncompletedCount + p.CreditCount != 0 || p.TotalSales != 0)
                .Select(x => x.ToExpando()).Cast<dynamic>().ToList();
        }
 
        #endregion

        #region ReportSalesDetail

        public static List<dynamic> ReportSalesDetail(IDB db, int year, int month, bool incNewOrder = false)
        {
            DateTime fromDate = new DateTime(year, month, 1), toDate = fromDate.AddMonths(1);

            var hasCurrency = typeof(Domain.Order).GetProperty("Currency") != null;

            var hSql = string.Format(@"
            select  year(COALESCE(inv.CreatedDate, ord.CreatedDate)), month(COALESCE(inv.CreatedDate, ord.CreatedDate)), day(COALESCE(inv.CreatedDate, ord.CreatedDate)), 
                    sum(case when ord.OrderStatus in ({3}) then 1 else 0 end),  
                    sum(case when ord.OrderStatus in ({2}) then 1 else 0 end), 
                    sum(case when ord.OrderStatus in ({5}) then 1 else 0 end),    
                    sum(case when ord.OrderStatus in ({4}) then 1 else 0 end),
                    sum(case ord.OrderStatus when {2} then ord.OrderTotal - ord.TotalCoupon - ord.TotalDiscount + ord.ShippingCost + ord.PaymentCost - ord.GiftCardSales when {4} then ord.OrderTotal else 0 end {{0}}),  
                    sum(case when recur.Id is null and ord.OrderStatus not in ({4},{5}) then 1 else 0 end),
                    sum(case when recur.Id is not null and ord.OrderStatus not in ({4},{5}) then 1 else 0 end), 
                    sum(case when recur.Order.Id = ord.Id and ord.OrderStatus not in ({4},{5}) then 1 else 0 end),
                    sum(case when recur.Id is null and ord.OrderStatus in ({2},{7}) then ord.OrderTotal - ord.TotalCoupon - ord.TotalDiscount + ord.ShippingCost + ord.PaymentCost - ord.GiftCardSales else (case when recur.Id is null and ord.OrderStatus = {4} then ord.OrderTotal else 0 end) end {{0}}),  
                    sum(case when recur.Id is not null and ord.OrderStatus in ({2},{7}) then ord.OrderTotal - ord.TotalCoupon - ord.TotalDiscount + ord.ShippingCost + ord.PaymentCost - ord.GiftCardSales else (case when recur.Id is not null and ord.OrderStatus = {4} then ord.OrderTotal else 0 end) end {{0}}),  
                    sum(case when recur.Order.Id = ord.Id and ord.OrderStatus in ({2},{7}) then ord.OrderTotal - ord.TotalCoupon - ord.TotalDiscount + ord.ShippingCost + ord.PaymentCost - ord.GiftCardSales else (case when recur.Order.Id = ord.Credited and ord.OrderStatus = {4} then ord.OrderTotal else 0 end) end {{0}})  
            from {0} as ord left join ord.Invoice inv
                    left join ord.Recurring as recur
            where COALESCE(inv.CreatedDate, ord.CreatedDate) >= '{1:yyyy-MM-dd}' and ord.OrderStatus in ({2},{3},{4},{5},{7}) ", typeof(Domain.Order).FullName, fromDate,
                (byte)OrderStatus.Sent, (byte)OrderStatus.Cancelled, (byte)OrderStatus.Credit, (byte)OrderStatus.PaymentWaiting, null, incNewOrder ? (byte)OrderStatus.New : 0);

            hSql += string.Format(@" and COALESCE(inv.CreatedDate, ord.CreatedDate) < '{0:yyyy-MM-dd}' 
            group by year(COALESCE(inv.CreatedDate, ord.CreatedDate)), month(COALESCE(inv.CreatedDate, ord.CreatedDate)), day(COALESCE(inv.CreatedDate, ord.CreatedDate)) ", toDate.Date);

            return GetList<object[]>(db, string.Format(hSql, hasCurrency ? "/isnull(ord.ExchangeRate,1)" : ""))
                .Select(arr => new
                {
                    Year = arr[0],
                    Month = arr[1],
                    Day = arr[2],
                    CanceledCount = arr[3],
                    SentCount = arr[4],
                    IncompletedCount = arr[5],
                    CreditCount = arr[6],
                    TotalSales = arr[7],
                    OrdersNonRecur = arr[8].SafeChangeType<int?>() ?? 0,
                    OrdersRecurring = arr[9].SafeChangeType<int?>() ?? 0,
                    OrdersRecurNew = arr[10].SafeChangeType<int?>() ?? 0,
                    TotalSalesNonRecur = arr[11].SafeChangeType<decimal?>() ?? 0,
                    TotalSalesRecurring = arr[12].SafeChangeType<decimal?>() ?? 0,
                    TotalSalesRecurNew = arr[13].SafeChangeType<decimal?>() ?? 0,
                })
                .Select(x => x.ToExpando()).Cast<dynamic>().ToList();
        }

        #endregion

        #region ReportManufacturer
        /// <summary>
        ///    Same as ReportSupplier
        /// </summary>
        public static List<dynamic> ReportManufacturer(IDB db, DateTime? fromDate, DateTime? toDate, string manufacturerIds, string supplierIds,
            string productIds, string categoryIds, int? custGroupId, int? cashRegisterId, int? userId, byte? type = null)
        {
            if (fromDate == null) return new List<dynamic>();

            var singleCate = !categoryIds.IsNullOrEmpty() && categoryIds.IndexOfAny(new[] { ',', ';' }) == -1;
            var hasCurrency = typeof(Domain.Order).GetProperty("Currency") != null;

            var hSql = string.Format(@"
            select  {{1}}, sum(odetails.Quantity), count(distinct ord.Id),
                    sum(odetails.Quantity*case when ord.OrderStatus = {4} then odetails.PriceAdm*(1+odetails.Vat) else odetails.PriceInc end {{0}}),   
                    sum(odetails.Quantity*case when ord.OrderStatus = {4} then odetails.PriceAdm else odetails.Price end {{0}}),  
                    sum(1.0*odetails.Quantity*isnull(odetails.CostPrice, prod.CostPrice)),
                    sum(odetails.Quantity*
                            case when ord.OrderStatus = {4} 
                                then (odetails.PriceAdm - odetails.Price)*(1.0 + odetails.Vat) 
                                else (odetails.CouponValue + odetails.DiscountValue +
                                        case when ord.OrderTotal = ord.ItemDiscountTotal + (case when ord.Coupon.Id is null then ord.TotalCoupon else 0.0 end) 
                                        then 0.0 
                                        else (odetails.PriceInc - odetails.CouponValue - odetails.DiscountValue)
                                            *(ord.TotalDiscount - ord.ItemDiscountTotal + (case when ord.Coupon.Id is null then 0.0 else ord.TotalCoupon end))
                                            /(ord.OrderTotal - ord.ItemDiscountTotal - (case when ord.Coupon.Id is null then ord.TotalCoupon else 0.0 end)) 
                                        end)
                            end {{0}}),    
                    sum(odetails.Quantity*
                            case when ord.OrderStatus = {4} 
                                then (odetails.PriceAdm - odetails.Price) 
                                else (odetails.CouponValue + odetails.DiscountValue +
                                        case when ord.OrderTotal = ord.ItemDiscountTotal + (case when ord.Coupon.Id is null then ord.TotalCoupon else 0.0 end) 
                                        then 0.0 
                                        else (odetails.PriceInc - odetails.CouponValue - odetails.DiscountValue)
                                            *(ord.TotalDiscount - ord.ItemDiscountTotal + (case when ord.Coupon.Id is null then 0.0 else ord.TotalCoupon end))
                                            /(ord.OrderTotal - ord.ItemDiscountTotal - (case when ord.Coupon.Id is null then ord.TotalCoupon else 0.0 end)) 
                                        end)/(1.0 + odetails.Vat)
                            end {{0}})
            from {0} as ord join ord.OrderDetails as odetails join odetails.Product as prod ", typeof(Domain.Order).FullName, "", null, null, (byte)OrderStatus.Credit);

            if (custGroupId != null)
                hSql += " join ord.Customer as cust join cust.CustomerCGroups as custGroup";

            if (singleCate)
                hSql += " join prod.CategoryProducts as catPro";

            hSql += string.Format(@"
            where ord.ReportDate >= '{2:yyyy-MM-dd}' and ord.OrderStatus in ({3},{4},{5}) and odetails.GC2reditNote is null ", null, null,
                fromDate, (byte)OrderStatus.Sent, (byte)OrderStatus.Credit, (byte)OrderStatus.PayBeforeDelivery);

            if (toDate != null)
                hSql += string.Format(" and ord.ReportDate < '{0:yyyy-MM-dd}' ", toDate.Value.AddDays(1).Date);

            if (type != null)
                hSql += string.Format(" and ord.Type = {0}", type);

            if (userId != null)
                hSql += string.Format(" and ord.UserId = {0} ", userId);

            if (!manufacturerIds.IsNullOrEmpty())
                hSql += string.Format(" and prod.Manufacturer.Id in ({0})", manufacturerIds);

            if (!supplierIds.IsNullOrEmpty())
                hSql += string.Format(" and prod.Supplier.Id in ({0})", supplierIds);

            if (!productIds.IsNullOrEmpty())
                hSql += string.Format(" and prod.Id in ({0})", productIds);

            if (custGroupId != null)
                hSql += string.Format(" and custGroup.Group.Id = {0} ", custGroupId);

            if (cashRegisterId != null)
                if (cashRegisterId < 0) hSql += string.Format(" and ord.Type = {0} ", OrderType.Web.Val());
                else hSql += " and ord.Type = " + OrderType.Pos.Val() + (cashRegisterId == 0 ? "" : (" and ord.CashRegisterNumber = " + cashRegisterId));

            if (!categoryIds.IsNullOrEmpty())
                if (singleCate) hSql += string.Format(" and catPro.Category.Id = {0} ", categoryIds);
                else
                {
                    var subcates = new List<Category>();
                    var cates = GetList<Category>(db, string.Format("from {0} as cate where cate.Id in ({1})", typeof(Category).FullName, categoryIds));
                    cates.Action(x => x.GetDescendants(subcates));
                    subcates.AddRange(cates);
                    hSql += string.Format(@" and prod.Id in (
                        select catPro.Product.Id from {0} as catPro where catPro.Category.Id in ({1})
                    )", typeof(CategoryProduct).FullName, subcates.Count == 0 ? "0" : subcates.Select(x => x.Id).ToString(","));
                }

            var hSqlSum = hSql;
            hSql += " group by prod.Manufacturer.Id ";

            var ret = GetList<object[]>(db, string.Format(hSql, hasCurrency ? "/isnull(ord.ExchangeRate,1)" : "", "prod.Manufacturer.Id"))
                .Select(arr => new
                {
                    Key = arr[0].SafeChangeType<int?>() ?? -1,
                    SumQty = arr[1],
                    Orders = arr[2],
                    TotalSalesInc = arr[3].SafeChangeType<decimal?>() ?? 0,
                    TotalSalesExc = arr[4],
                    TotalCostExc = arr[5],
                    TotalDiscountInc = arr[6].SafeChangeType<decimal?>() ?? 0,
                    TotalDiscountExc = arr[7]
                })
                .Where(p => p.Orders.SafeChangeType<int?>() > 0).ToList();

            var retSum = GetList<object[]>(db, string.Format(hSqlSum, hasCurrency ? "/isnull(ord.ExchangeRate,1)" : "", "0"))
                .Select(arr => new
                {
                    Key = arr[0].SafeChangeType<int>(),
                    SumQty = arr[1],
                    Orders = arr[2],
                    TotalSalesInc = arr[3].SafeChangeType<decimal?>() ?? 0,
                    TotalSalesExc = arr[4],
                    TotalCostExc = arr[5],
                    TotalDiscountInc = arr[6].SafeChangeType<decimal?>() ?? 0,
                    TotalDiscountExc = arr[7]
                }).ToList();

            var ids = ret.Select(x => x.Key.SafeChangeType<int>()).ToList();
            var lst = db.DataService.GetList<Manufacturer>(ids) ?? new List<Manufacturer>();

            return ret.Concat(retSum).Join(lst.Concat(new[] { new Manufacturer(), new Manufacturer() { Id = -1 } }), r => r.Key, s => s.Id, (r, s) => new
            {
                Manufacturer = s,
                r.Key,
                r.SumQty,
                r.Orders,
                IncomeRatio = r.Key == 0 ? 100m : (retSum.Count == 0 || retSum[0].TotalSalesInc == retSum[0].TotalDiscountInc ? 0m : ((r.TotalSalesInc - r.TotalDiscountInc) * 100) / (retSum[0].TotalSalesInc - retSum[0].TotalDiscountInc)),
                r.TotalSalesInc,
                r.TotalSalesExc,
                r.TotalCostExc,
                r.TotalDiscountInc,
                r.TotalDiscountExc
            }.ToExpando()).Cast<dynamic>().ToList();
        }

        #endregion

        #region ReportSupplier

        public static List<dynamic> ReportSupplier(IDB db, DateTime? fromDate, DateTime? toDate, string manufacturerIds, string supplierIds,
            string productIds, string categoryIds, int? custGroupId, int? cashRegisterId, int? userId, byte? type = null)
        {
            if (fromDate == null) return new List<dynamic>();

            var singleCate = !categoryIds.IsNullOrEmpty() && categoryIds.IndexOfAny(new[] {',', ';'}) == -1;
            var hasCurrency = typeof(Domain.Order).GetProperty("Currency") != null;

            var hSql = string.Format(@"
            select  {{1}}, sum(odetails.Quantity), count(distinct ord.Id),
                    sum(odetails.Quantity*case when ord.OrderStatus = {4} then odetails.PriceAdm*(1+odetails.Vat) else odetails.PriceInc end {{0}}),   
                    sum(odetails.Quantity*case when ord.OrderStatus = {4} then odetails.PriceAdm else odetails.Price end {{0}}),  
                    sum(1.0*odetails.Quantity*isnull(odetails.CostPrice, prod.CostPrice)),
                    sum(odetails.Quantity*
                            case when ord.OrderStatus = {4} 
                                then (odetails.PriceAdm - odetails.Price)*(1.0 + odetails.Vat) 
                                else (odetails.CouponValue + odetails.DiscountValue +
                                        case when ord.OrderTotal = ord.ItemDiscountTotal + (case when ord.Coupon.Id is null then ord.TotalCoupon else 0.0 end) 
                                        then 0.0 
                                        else (odetails.PriceInc - odetails.CouponValue - odetails.DiscountValue)
                                            *(ord.TotalDiscount - ord.ItemDiscountTotal + (case when ord.Coupon.Id is null then 0.0 else ord.TotalCoupon end))
                                            /(ord.OrderTotal - ord.ItemDiscountTotal - (case when ord.Coupon.Id is null then ord.TotalCoupon else 0.0 end)) 
                                        end)
                            end {{0}}),    
                    sum(odetails.Quantity*
                            case when ord.OrderStatus = {4} 
                                then (odetails.PriceAdm - odetails.Price) 
                                else (odetails.CouponValue + odetails.DiscountValue +
                                        case when ord.OrderTotal = ord.ItemDiscountTotal + (case when ord.Coupon.Id is null then ord.TotalCoupon else 0.0 end) 
                                        then 0.0 
                                        else (odetails.PriceInc - odetails.CouponValue - odetails.DiscountValue)
                                            *(ord.TotalDiscount - ord.ItemDiscountTotal + (case when ord.Coupon.Id is null then 0.0 else ord.TotalCoupon end))
                                            /(ord.OrderTotal - ord.ItemDiscountTotal - (case when ord.Coupon.Id is null then ord.TotalCoupon else 0.0 end)) 
                                        end)/(1.0 + odetails.Vat)
                            end {{0}})
            from {0} as ord join ord.OrderDetails as odetails join odetails.Product as prod ", typeof(Domain.Order).FullName, "", null, null, (byte)OrderStatus.Credit);

            if (custGroupId != null)
                hSql += " join ord.Customer as cust join cust.CustomerCGroups as custGroup";

            if (singleCate)
                hSql += " join prod.CategoryProducts as catPro";

            hSql += string.Format(@"
            where ord.ReportDate >= '{2:yyyy-MM-dd}' and ord.OrderStatus in ({3},{4},{5}) and odetails.GC2reditNote is null ", null, null,
                fromDate, (byte)OrderStatus.Sent, (byte)OrderStatus.Credit, (byte)OrderStatus.PayBeforeDelivery);

            if (toDate != null)
                hSql += string.Format(" and ord.ReportDate < '{0:yyyy-MM-dd}' ", toDate.Value.AddDays(1).Date);

            if (type != null)
                hSql += string.Format(" and ord.Type = {0}", type);

            if (userId != null)
                hSql += string.Format(" and ord.UserId = {0} ", userId);

            if (!manufacturerIds.IsNullOrEmpty())
                hSql += string.Format(" and prod.Manufacturer.Id in ({0})", manufacturerIds);

            if (!supplierIds.IsNullOrEmpty())
                hSql += string.Format(" and prod.Supplier.Id in ({0})", supplierIds);

            if (!productIds.IsNullOrEmpty())
                hSql += string.Format(" and prod.Id in ({0})", productIds);

            if (custGroupId != null)
                hSql += string.Format(" and custGroup.Group.Id = {0} ", custGroupId);

            if (cashRegisterId != null)
                if (cashRegisterId < 0) hSql += string.Format(" and ord.Type = {0} ", OrderType.Web.Val());
                else hSql += " and ord.Type = " + OrderType.Pos.Val() + (cashRegisterId == 0 ? "" : (" and ord.CashRegisterNumber = " + cashRegisterId));

            if (!categoryIds.IsNullOrEmpty())
                if (singleCate) hSql += string.Format(" and catPro.Category.Id = {0} ", categoryIds);
                else
                {
                    var subcates = new List<Category>();
                    var cates = GetList<Category>(db, string.Format("from {0} as cate where cate.Id in ({1})", typeof(Category).FullName, categoryIds));
                    cates.Action(x => x.GetDescendants(subcates));
                    subcates.AddRange(cates);
                    hSql += string.Format(@" and prod.Id in (
                        select catPro.Product.Id from {0} as catPro where catPro.Category.Id in ({1})
                    )", typeof(CategoryProduct).FullName, subcates.Count == 0 ? "0" : subcates.Select(x => x.Id).ToString(","));
                }

            var hSqlSum = hSql;
            hSql += " group by prod.Supplier.Id ";

            var ret = GetList<object[]>(db, string.Format(hSql, hasCurrency ? "/isnull(ord.ExchangeRate,1)" : "", "prod.Supplier.Id"))
                .Select(arr => new
                {
                    Key = arr[0].SafeChangeType<int?>() ?? -1, SumQty = arr[1], Orders = arr[2],
                    TotalSalesInc = arr[3].SafeChangeType<decimal?>() ?? 0, TotalSalesExc = arr[4], TotalCostExc = arr[5], 
                    TotalDiscountInc = arr[6].SafeChangeType<decimal?>() ?? 0, TotalDiscountExc = arr[7]
                })
                .Where(p => p.Orders.SafeChangeType<int?>() > 0).ToList();

            var retSum = GetList<object[]>(db, string.Format(hSqlSum, hasCurrency ? "/isnull(ord.ExchangeRate,1)" : "", "0"))
                .Select(arr => new
                {
                    Key = arr[0].SafeChangeType<int>(), SumQty = arr[1], Orders = arr[2],
                    TotalSalesInc = arr[3].SafeChangeType<decimal?>() ?? 0, TotalSalesExc = arr[4], TotalCostExc = arr[5], 
                    TotalDiscountInc = arr[6].SafeChangeType<decimal?>() ?? 0, TotalDiscountExc = arr[7]
                }).ToList();

            var ids = ret.Select(x => x.Key.SafeChangeType<int>()).ToList();
            var lst = db.DataService.GetList<Supplier>(ids) ?? new List<Supplier>();

            return ret.Concat(retSum).Join(lst.Concat(new[] { new Supplier(), new Supplier(){Id = -1} }), r => r.Key, s => s.Id, (r, s) => new
            {
                Supplier = s, r.Key, r.SumQty, r.Orders,
                IncomeRatio = r.Key == 0 ? 100m : (retSum.Count == 0 || retSum[0].TotalSalesInc == retSum[0].TotalDiscountInc ? 0m : ((r.TotalSalesInc - r.TotalDiscountInc) * 100) / (retSum[0].TotalSalesInc - retSum[0].TotalDiscountInc)),
                r.TotalSalesInc, r.TotalSalesExc, r.TotalCostExc, r.TotalDiscountInc, r.TotalDiscountExc
            }.ToExpando()).Cast<dynamic>().ToList();
        }

        #endregion

        #region ReportCust

        public static List<ReportCustModel> ReportCust(IDB db, DateTime? fromDate, DateTime? toDate, string groupIds = null,
            string keyword = null, string categoryIds = null, string productIds = null)
        {
            if (toDate != null) toDate = toDate.Value.AddDays(1);

            int iVal;
            if (categoryIds != null)
                categoryIds = categoryIds.Split(new[] { ',', ';' }).Where(x => int.TryParse(x, out iVal)).ToString(",");

            if (productIds != null)
                productIds = productIds.Split(new[] { ',', ';' }).Where(x => int.TryParse(x, out iVal)).ToString(",");

            var args = new List<System.Tuple<string, string>>();
            var hasCurrency = typeof(Domain.Order).GetProperty("Currency") != null;

            var hSel = string.Format(@"
            select  ord001.Customer.Id, 
                    sum(case when ord001.OrderStatus in ({2}) then 1 else 0 end),
                    sum(case when ord001.OrderStatus in ({3},{7}) then 1 else 0 end),  
                    sum(case when ord001.OrderStatus in ({4}) then 1 else 0 end),
                    sum(case when ord001.OrderStatus in ({5},{6},{8}) then 1 else 0 end),
                    sum(case  
                        when ord001.OrderStatus in ({2},{5},{6},{8}) then ord001.OrderTotal - ord001.TotalCoupon - ord001.TotalDiscount + ord001.ShippingCost + ord001.PaymentCost - ord001.GiftCardSales
                        when ord001.OrderStatus = {4} then ord001.OrderTotal else 0 end {{1}})
            from {0} as ord001 {{0}} ", typeof(Domain.Order).FullName, null, (byte)OrderStatus.Sent,
                (byte)OrderStatus.Cancelled, (byte)OrderStatus.Credit, 0/*(byte)OrderStatus.New*/, (byte)OrderStatus.PayBeforeDelivery,
                0/*(byte)OrderStatus.PaymentWaiting*/, 0/*(byte)OrderStatus.Processing*/);

            var hWhere = string.Format(@"
            where ord001.ReportDate >= '{1:yyyy-MM-dd}' ", null, fromDate);

            if (toDate != null)
                hWhere += string.Format(" and ord001.ReportDate < '{0:yyyy-MM-dd}' ", toDate.Value.Date);

            var hJoinEx = "";
            if (!string.IsNullOrEmpty(keyword))
            {
                hJoinEx = " join ord001.Customer as cust001 ";
                hWhere += string.Format(@" and (cust001.ContactName like :keyword or cust001.DeliverName like :keyword or cust001.CompanyName like :keyword or cust001.Email like :keyword )");
                args.Add(new System.Tuple<string, string>("keyword", "%" + keyword + "%"));
            }

            if (!groupIds.IsNullOrEmpty())
            {
                hWhere += string.Format(@" and ord001.Customer.Id in (
                    select custCGrp.Customer.Id from {0} as custCGrp where custCGrp.Group.Id in ({1})
                )", typeof(Domain.CustomerCGroup).FullName, groupIds);
            }

            var hSql = string.Format(hSel + hWhere, hJoinEx, hasCurrency ? "/isnull(ord001.ExchangeRate,1)" : "");

            if (!productIds.IsNullOrEmpty() || !categoryIds.IsNullOrEmpty())
            {
                var tmp = hWhere.Replace("ord001", "ord002").Replace("cust001", "cust002").Replace("custCGrp001", "custCGrp002");
                hSql += string.Format(@" 
                and ord001.Id in (
                    select ord002.Id 
                    from {0} as ord002 join ord002.OrderDetails as odetails
                        join odetails.Product as odprod {1} 
                ", typeof(Domain.Order).FullName, hJoinEx.Replace("cust001", "cust002").Replace("ord001", "ord002"));

                hSql += tmp;

                if (!productIds.IsNullOrEmpty())
                    hSql += string.Format(" and odprod.Id in ({0})", productIds);

                if (!categoryIds.IsNullOrEmpty())
                {
                    var subcates = new List<Category>();
                    var cates = GetList<Category>(db, string.Format("from {0} as cate where cate.Id in ({1})", typeof(Category).FullName, categoryIds));
                    //cates.Action(x => x.GetDescendants(subcates));
                    subcates.AddRange(cates);
                    hSql += string.Format(@" and odprod.Id in (
                    select catPro.Product.Id from {0} as catPro where catPro.Category.Id in ({1})
                    )", typeof(Domain.CategoryProduct).FullName, subcates.Count == 0 ? "0" : subcates.Select(x => x.Id).ToString(","));
                }

                hSql += " ) ";
            }

            hSql += " group by ord001.Customer.Id ";

            var ret = GetList<object[]>(db, hSql, args.ToArray())
                .Select(arr => new
                {
                    CustomerId = arr[0], SentCount = arr[1], CanceledCount = arr[2], 
                    CreditCount = arr[3], NewCount = arr[4], TotalSales = arr[5]
                }).ToList();

            var ids = ret.Select(x => (int)Convert.ChangeType(x.CustomerId, typeof(int))).ToList();
            var lst = new List<Domain.Customer>();
            for (var i = 0; i < ids.Count/100 + 1; i ++)
            {
                var lstTmp = ids.GetPage(i + 1, 100);
                if (lstTmp.Count != 0) lst.AddRange(db.DataService.GetList<Domain.Customer>(lstTmp));
            }

            return ret.Join(lst, r => r.CustomerId, p => p.Id, (r, p) => new ReportCustModel
            {
               Id = r.CustomerId.SafeChangeType<int>(),
               Name = p.ContactName.IfNull(p.DeliverName),
               CreatedDate = p.CreatedDate,
               CompanyInfo = p.CompanyName,
               DeliverAddress = string.Format("{0} {1} {2} {3}",
                    string.IsNullOrEmpty(p.DeliverAddress) ? "" : p.DeliverAddress + ",", p.DeliverPostnr, p.DeliverPosted, string.IsNullOrEmpty(p.DeliverCity) ? "" : ", " + p.DeliverCity),
               BillingAddress = string.Format("{0} {1} {2} {3}",
                    string.IsNullOrEmpty(p.BillingAddress) ? "" : p.BillingAddress + ",", p.BillingPostnr, p.BillingPosted, string.IsNullOrEmpty(p.BillingCity) ? "" : ", " + p.BillingCity),
               Email = p.Email,
               NewCount = r.NewCount.SafeChangeType<int>(),
               SentCount = r.SentCount.SafeChangeType<int>(),
               CanceledCount = r.CanceledCount.SafeChangeType<int>(),
               CreditCount = r.CreditCount.SafeChangeType<int>(),
               TotalSales = r.TotalSales.SafeChangeType<decimal?>().ToOMoney(true),
            }).Where(x => x.NewCount + x.SentCount + x.CanceledCount + x.CreditCount > 0).ToList();
        }

        #endregion

        #region ReportInvoice

        public static System.Tuple<List<ReportInvoiceModel>, List<ReportInvoiceSummaryModel>> ReportInvoice(IDB db, DateTime? fromDate, DateTime? toDate,
            string currency, int pageIndex, int pageSize, out int totalRows,
            string sortField = "Id", SortDirection sortDir = SortDirection.Ascending, bool totalSummary = false, byte? type = null, List<int> orderIds = null)
        {
            totalRows = 0;

            #region Sql
            if (fromDate == null && orderIds == null)
                return new System.Tuple<List<ReportInvoiceModel>, List<ReportInvoiceSummaryModel>>(
                    new List<ReportInvoiceModel>(), new List<ReportInvoiceSummaryModel>());

            if (toDate != null && orderIds == null) toDate = toDate.Value.AddDays(1);
            var hasCurrency = typeof(Domain.Order).GetProperty("Currency") != null;
            var hSel0 = string.Format(@"
            select  ord.Id,invoice.Id, {2}, invoice.CreatedDate, ord.Credited, ord.TotalCoupon, ord.TotalDiscount, 
                    ord.PaymentCost, ord.ShippingCost, ord.VatTotal, ord.PaymentMethod.Id,
                    case ord.OrderStatus
                        when {0} then ord.OrderTotal - ord.TotalCoupon - ord.TotalDiscount - ord.GiftCardSales 
                        when {1} then ord.OrderTotal - ord.ShippingCost - ord.PaymentCost else 0 end,
                    0.0 as OrderTotalNoVAT,
                    ord.PaymentVat, ord.ShippingVat, ord.GiftCardSales, ord.GiftCardTotal + ord.GiftCardTotalPos,
                    ord.SplitPayment, ord.SplitPayData, ord.RoundingUp, ord.PaymentData
            ", (byte)OrderStatus.Sent, (byte)OrderStatus.Credit, hasCurrency ? "ord.Currency" : "''");

            var hSel02 = string.Format(@"
            select  {{0}} odetails.Vat, 
                    sum(odetails.Quantity * case when odetails.GC2reditNote is null then 1.0 else 0.0 end * case ord.OrderStatus when {1} then odetails.PriceAdm*(1+odetails.Vat) else odetails.PriceInc end),
                    sum(odetails.Quantity * case when odetails.GC2reditNote is null then 1.0 else 0.0 end *
                            case ord.OrderStatus
                                when {1} then (odetails.PriceAdm - odetails.Price)*(1 + odetails.Vat) 
                                else odetails.CouponValue + odetails.DiscountValue + 
                                    case when ord.OrderTotal = ord.ItemDiscountTotal + (case when ord.Coupon.Id is null then ord.TotalCoupon else 0.0 end) 
                                    then 0.0 
                                    else (odetails.PriceInc - odetails.CouponValue - odetails.DiscountValue)
                                        *(ord.TotalDiscount - ord.ItemDiscountTotal + case when ord.Coupon.Id is null then 0.0 else ord.TotalCoupon end)
                                        /(ord.OrderTotal - ord.ItemDiscountTotal - (case when ord.Coupon.Id is null then ord.TotalCoupon else 0.0 end)) 
                                    end
                                end)
           ", (byte)OrderStatus.Sent, (byte)OrderStatus.Credit);

            var hSel1 = string.Format(@"
            select  {2}, sum(ord.TotalCoupon), sum(ord.TotalDiscount + ord.OrderTotalEx), 
                    sum(ord.PaymentCost), sum(ord.ShippingCost), sum(ord.VatTotal), ord.PaymentMethod.Id,
                    sum(case ord.OrderStatus 
                        when {0} then ord.OrderTotal - ord.TotalCoupon - ord.TotalDiscount - ord.GiftCardSales
                        when {1} then ord.OrderTotal - ord.ShippingCost - ord.PaymentCost else 0 end),
                    0.0 as TotalHasVat,
                    0.0 as TotalNotHasVat,
                    0.0 as TotalExc,
                    sum(ord.PaymentCost/(1+ord.PaymentVat)), sum(ord.ShippingCost/(1+ord.ShippingVat)), sum(ord.GiftCardSales), 
                    sum((ord.GiftCardTotal + ord.GiftCardTotalPos) * case when ord.OrderTotal = 0 then 0.0 else (ord.OrderTotal - ord.GiftCardSales)/ord.OrderTotal end), 
                    ord.ShippingVat, ord.PaymentVat,
                    sum(cast(SplitCashTotal as float) * case when ord.OrderTotal = 0 then 0.0 else (ord.OrderTotal - ord.GiftCardSales)/ord.OrderTotal end) as CashTotal, 
                    sum(cast(SplitCardTotal as float) * case when ord.OrderTotal = 0 then 0.0 else (ord.OrderTotal - ord.GiftCardSales)/ord.OrderTotal end) as CreditCardTotal
            ", (byte)OrderStatus.Sent, (byte)OrderStatus.Credit, hasCurrency ? "ord.Currency" : "''");

            var hSel13 = string.Format(@"
            select  {2}, ord.PaymentMethod.Id,
                    sum(odetails.Quantity * odetails.Vat * case when odetails.GC2reditNote is null then 1.0 else 0.0 end *
                            case when ord.OrderStatus = {1} 
                                then (odetails.PriceAdm - odetails.Price)*(1 + odetails.Vat) 
                                else odetails.CouponValue + odetails.DiscountValue +
                                        case when ord.OrderTotal = ord.ItemDiscountTotal + (case when ord.Coupon.Id is null then ord.TotalCoupon else 0.0 end) 
                                        then 0.0 
                                        else (odetails.PriceInc - odetails.CouponValue - odetails.DiscountValue)
                                            *(ord.TotalDiscount - ord.ItemDiscountTotal + (case when ord.Coupon.Id is null then 0.0 else ord.TotalCoupon end))
                                            /(ord.OrderTotal - ord.ItemDiscountTotal - (case when ord.Coupon.Id is null then ord.TotalCoupon else 0.0 end)) 
                                        end
                            end/(1 + odetails.Vat))
                    ", OrderStatus.Sent.Val(), OrderStatus.Credit.Val(), hasCurrency ? "ord.Currency" : "''");

            var hFrom = string.Format(@"
            from {0} as invoice join invoice.Order as ord {{0}}
            where ord.Invoice.Id is not null {{1}} ", typeof(Domain.Invoice).FullName);

            if (fromDate != null && orderIds == null)
                hFrom += string.Format(" and ord.ReportDate >= '{0:yyyy-MM-dd}' ", fromDate.Value);

            if (toDate != null && orderIds == null)
                hFrom += string.Format(" and ord.ReportDate < '{0:yyyy-MM-dd}' ", toDate.Value.Date);

            if (orderIds != null)
                hFrom += string.Format(" and ord.Id in ({0}) ", orderIds.Count == 0 ? "0" : orderIds.ToString(", "));

            if (!currency.IsNullOrEmpty() && typeof(Domain.Order).GetProperty("Currency") != null)
                hFrom += string.Format(" and ord.Currency = '{0}' ", currency);

            if (type != null)
                hFrom += string.Format(" and ord.Type = {0}", type);

            var hSql0 = hSel0 + string.Format(hFrom, "", "");
            var hSql1 = hSel1 + string.Format(hFrom, "", "") + string.Format(" group by {0} ord.PaymentMethod.Id, ord.ShippingVat, ord.PaymentVat  ", hasCurrency ? "ord.Currency, " : "");
            var hSql13 = hSel13 + string.Format(hFrom, " join ord.OrderDetails as odetails ", " and (ord.TotalDiscount <> 0 or ord.TotalCoupon <> 0) ") + string.Format(" group by {0} ord.PaymentMethod.Id ", hasCurrency ? "ord.Currency, " : "");

            hSql0 += string.Format(" order by {0} {1}", (sortField.InList("Id", "CreatedDate") ? "invoice." : "ord.") + sortField, GetDir(sortDir));
            
            #endregion

            #region List

            #region ret00

            var ret0 = GetList<object[]>(db, hSql0, pageIndex, pageSize, out totalRows)
                .Select(arr => new
                {
                    OrderId = arr[0].SafeChangeType<int?>(),
                    InvoiceId = arr[1].SafeChangeType<int?>(),
                    Currency = (arr[2].SafeChangeType<string>() ?? "").ToUpper(),
                    CreatedDate = arr[3].SafeChangeType<DateTime?>(),
                    Credited = arr[4].SafeChangeType<int?>(),
                    TotalCoupon = arr[5].SafeChangeType<decimal?>(),
                    TotalDiscount = arr[6].SafeChangeType<decimal?>(),
                    PaymentCost = arr[7].SafeChangeType<decimal?>(),
                    ShippingCost = arr[8].SafeChangeType<decimal?>(),
                    VatTotal = arr[9].SafeChangeType<decimal?>(),
                    PaymentMethodId = arr[10].SafeChangeType<int?>(),
                    OrderTotal = arr[11].SafeChangeType<decimal?>(),
                    //OrderTotalNoVAT = arr[12].SafeChangeType<decimal?>(),
                    PaymentVat = arr[13].SafeChangeType<decimal?>(),
                    ShippingVat = arr[14].SafeChangeType<decimal?>(),
                    GiftCardSales = arr[15].SafeChangeType<decimal?>(),
                    GiftCardTotal = arr[16].SafeChangeType<decimal?>(),
                    SplitPayment = arr[17].SafeChangeType<int>(),
                    SplitPayData = arr[18].SafeChangeType<string>(),
                    RoundingUp = arr[19].SafeChangeType<decimal?>(),
                    PaymentData = arr[20].SafeChangeType<string>()
                }).ToList(); 

            #endregion
            #region ret02

            var hSql02 = string.Format(hSel02, "ord.Id,") + string.Format(hFrom, " join ord.OrderDetails as odetails ", pageSize > 200 ? "  " : string.Format(" and ord.Id in ({0}) ", ret0.Count == 0 ? "0" : ret0.Select(x => x.OrderId).ToString(",")))
                        + " group by ord.Id,odetails.Vat ";

            var ret02 = GetList<object[]>(db, hSql02)
                .Select(arr => new
                {
                    OrderId = arr[0].SafeChangeType<int?>(),
                    Vat = arr[1].SafeChangeType<decimal?>(),
                    TotalSalesWDisc = arr[2].SafeChangeType<decimal?>() - arr[3].SafeChangeType<decimal?>()
                }).GroupBy(x => x.OrderId).ToDictionary(x => x.Key, x => x.ToList());

            #endregion

            var vats = VatMgr.GetAll(db).Select(x => new { x.Id, x.Name, Value = (decimal)x.Value }).ToList();
            var paymentMethods = Mapper.Map<List<PaymentMethod>, List<PaymentMethodModel>>(
                db.DataService.GetAll<PaymentMethod>().Where(x => x.Id == 20 || x.AnyDepend(db)).ToList())
                .OrderBy(m => m.Id)
                .Select(x => new ReportInvoiceModel.PaymentModel() { Id = x.Id, Name = x.Name }).ToList();
            var diPayment = paymentMethods.ToDictionary(x => x.Id, x => x.Name);
            var ids = ret0.Where(x => x.Credited != null).Select(x => (int)Convert.ChangeType(x.Credited, typeof(int))).Distinct().ToList();
            var diCredited = (db.DataService.GetList<Domain.Order>(ids) ?? new List<Domain.Order>()).ToDictionary(x => x.Id, x => x);
            var diOCredits = GetList<object[]>(db, "select ord.Id,ocredit.Invoice.Id " + string.Format(hFrom, " join ord.OriginCredits as ocredit ", ""))
                .ToDictionarySafe(x => x[0].SafeChangeType<int>(), x => x[1].SafeChangeType<int?>());
            var incVatTxt = ModExtensions.GetDisplayName<ReportInvoiceModel,string>(m => m.IncVat);

            #region Items
            #region ret1

            Func<int, string, decimal?, List<System.Tuple<int, decimal>>> fGetSplitPays = (splitPayment, splitPayData, roundingUp) =>
            {
                if (splitPayment == 0) return new List<System.Tuple<int, decimal>>();
         
                return Enum.GetValues(typeof (SplitPaymentType))
                .Cast<int>().Where(m => 0 != (m & splitPayment)).Select(v =>
                {
                    bool rounding;
                    return new
                    {
                        PaymentMethodId = v.InList(SplitPaymentType.Cash) ? 18 : v.InList(SplitPaymentType.Gift) ? 20 : v.InList(SplitPaymentType.Credit) ? 19 : 0,
                        Total = ((SplitPaymentType) v).GetSplitPaymentRate(splitPayment, splitPayData, 1, roundingUp ?? 0, out rounding) + (rounding ? (decimal?)(roundingUp ?? 0) : 0)
                    };
                })
                .Select(m => new System.Tuple<int, decimal>(m.PaymentMethodId, m.Total ?? 0)).ToList();
            };
 
            var ret1 = ret0.Select(x =>
            {
                string payment;
                Domain.Order credited = null;
                List<int?> ocredits;
                diOCredits.TryGetValue(x.OrderId ?? 0, out ocredits);
                diPayment.TryGetValue(x.PaymentMethodId ?? 0, out payment);
                if (x.Credited != null) diCredited.TryGetValue(x.Credited ?? 0, out credited);
                var splitPayments = fGetSplitPays(x.SplitPayment, x.SplitPayData, x.RoundingUp);
                var spRate = x.OrderTotal + x.GiftCardSales == 0m ? 0 : x.OrderTotal / (x.OrderTotal + x.GiftCardSales);
                return new
                {
                    x.InvoiceId,
                    x.Currency,
                    x.CreatedDate,
                    x.OrderId,
                    x.OrderTotal,
                    //x.OrderTotalNoVAT,
                    x.ShippingCost,
                    x.PaymentCost,
                    x.VatTotal,
                    PaymentMethod = new { Id = x.PaymentMethodId, Name = payment },
                    DiscountTotal = (x.TotalCoupon ?? 0) + (x.TotalDiscount ?? 0),
                    Credited = credited == null && ocredits == null
                        ? null
                        : new int?[] { credited.SafeProp(m => m.Invoice.SafeProp(w => w.Id)) }
                            .Concat(ocredits ?? new List<int?>())
                            .Where(c => c > 0).ToString(", "),
                    x.PaymentVat, x.ShippingVat, x.GiftCardSales,
                    GiftCardTotal = x.GiftCardTotal * spRate,
                    GiftCardTotalOri = x.GiftCardTotal,
                    CashTotal = (decimal?)splitPayments.FirstOrDefault(m => m.Item1 == 18).SafeProp(m => m.Item2* spRate) ?? 0,
                    CashTotalOri = (decimal?)splitPayments.FirstOrDefault(m => m.Item1 == 18).SafeProp(m => m.Item2) ?? 0,
                    CreditCardTotal = (decimal?)splitPayments.FirstOrDefault(m => m.Item1 == 19).SafeProp(m => m.Item2 * spRate) ?? 0,
                    CreditCardTotalOri = (decimal?)splitPayments.FirstOrDefault(m => m.Item1 == 19).SafeProp(m => m.Item2) ?? 0,
                    CardInfo = x.PaymentMethodId == 19|| splitPayments.Any(m => m.Item1 == 19) ? x.PaymentData.ParseTerminalTrans().SafeProp(m => new { Name = m.Item1, Amount = m.Item2 }) : null
                };
            }).ToList();
            
            #endregion
            #region lst

            var lst = ret1.Select(x =>
            {
                var orderModel = new OrderModel() { Currency = x.Currency, Id = x.OrderId ?? 0 };
                var ret = new ReportInvoiceModel()
                {
                    Id = x.InvoiceId ?? 0,
                    OrderId = x.OrderId ?? 0,
                    Currency = x.Currency,
                    CreatedDate = x.CreatedDate,
                    Credited = x.Credited,
                    OrderTotal = x.OrderTotal.ToOMoneyMc(orderModel),
                    //OrderTotalNoVAT = x.OrderTotalNoVAT.ToOMoneyMc(orderModel),  
                    OrderTotalNoVAT = new OMoneyMc(),
                    DiscountTotal = x.DiscountTotal.NullIf(w => w == 0).ToOMoneyMc(orderModel),
                    ShippingCost = x.ShippingCost.ToOMoneyMc(orderModel),
                    PaymentCost = x.PaymentCost.ToOMoneyMc(orderModel),
                    PaymentVat = x.PaymentVat.Value,
                    ShippingVat = x.ShippingVat.Value,
                    GiftCardSales = x.GiftCardSales,
                    CardType = x.CardInfo.SafeProp(w => w.Name),
                    CardAmount = (decimal?)x.CardInfo.SafeProp(w => w.Amount),
                    PaymentMethodId = x.PaymentMethod.Id,
                    PaymentMethods = paymentMethods.Select(p => 
                    {
                        var totalOri = p.Id == x.PaymentMethod.Id || (p.Id == 20 && (x.GiftCardTotalOri ?? 0) != 0) || (p.Id == 18 && x.CashTotalOri != 0) || (p.Id == 19 && x.CreditCardTotalOri != 0)
                                ? ((p.Id == x.PaymentMethod.Id ? x.OrderTotal + x.GiftCardSales - x.GiftCardTotalOri : 0) + (p.Id == 20 ? x.GiftCardTotalOri : 0) + (p.Id == 18 ? (18 == x.PaymentMethod.Id ? -1 * x.CreditCardTotalOri : x.CashTotalOri) : 0) + (p.Id == 19 ? (19 == x.PaymentMethod.Id ? -1 * x.CashTotalOri : x.CreditCardTotalOri) : 0))
                                : 0m;
                        var tmp = new ReportInvoiceModel.PaymentModel()
                        {
                            Id = p.Id,
                            Name = p.Name + " " + incVatTxt,
                            Total = p.Id == x.PaymentMethod.Id || (p.Id == 20 && (x.GiftCardTotal ?? 0) != 0) || (p.Id == 18 && x.CashTotal != 0) || (p.Id == 19 && x.CreditCardTotal != 0)
                                ? ((p.Id == x.PaymentMethod.Id ? x.OrderTotal - x.GiftCardTotal : 0) + (p.Id == 20 ? x.GiftCardTotal : 0) + (p.Id == 18 ? (18 == x.PaymentMethod.Id ? -1 * x.CreditCardTotal : x.CashTotal) : 0) + (p.Id == 19 ? (19 == x.PaymentMethod.Id ? -1 * x.CashTotal : x.CreditCardTotal) : 0)).ToOMoneyMc(orderModel)
                                : new OMoneyMc(),
                        };

                        tmp.TotalGcSales = (totalOri ?? 0) - (((decimal?)tmp.Total) ?? 0);

                        return tmp;
                    }).ToList(),
                    Vats = vats.Select(v =>
                    {
                        var vLst = ret02.SafeGet(x.OrderId);
                        return new ReportInvoiceModel.VatModel()
                        {
                            Id = v.Id, Name = v.Name, Value = v.Value,
                            PaymentCost = x.PaymentVat.Value == v.Value ? (x.PaymentCost ?? 0) : 0,
                            ShippingCost = x.ShippingVat.Value == v.Value ? (x.ShippingCost ?? 0) : 0,
                            Total = vLst.FirstOrDefault(z => z.Vat == v.Value).SafeProp(z => z.TotalSalesWDisc).ToOMoneyMc(orderModel),
                        };
                    }).ToList(),
                };
                return ret;
            }).ToList();
            
            #endregion
            #endregion

            #endregion

            #region SummaryRows

            #region ret12

            var hSql12 = string.Format(hSel02, hasCurrency ? "ord.Currency," : "'',") + string.Format(hFrom, " join ord.OrderDetails as odetails ", "")
                + string.Format(" group by {0} odetails.Vat ", hasCurrency ? "ord.Currency," : "");
            var ret12 = GetList<object[]>(db, hSql12)
                .Select(arr => new
                {
                    Currency = (arr[0].SafeChangeType<string>() ?? "").ToUpper(),
                    Vat = arr[1].SafeChangeType<decimal?>(),
                    TotalSalesWDisc = arr[2].SafeChangeType<decimal?>() - arr[3].SafeChangeType<decimal?>(),
                })
                .ToList();

            #endregion
            #region curList

            var ret13 = GetList<object[]>(db, hSql13)
               .Select(arr => new
               {
                   Currency = (arr[0].SafeChangeType<string>() ?? "").ToUpper(),
                   PaymentMethodId = arr[1].SafeChangeType<int?>(),
                   VatCoupDisc = arr[2].SafeChangeType<decimal?>(),
               }).GroupBy(x => x.PaymentMethodId).ToDictionary(x => x.Key, x => x.ToList());

            var curListTmp = GetList<object[]>(db, hSql1)
                .Select(arr =>
                {
                    var curr = (arr[0].SafeChangeType<string>() ?? "").ToUpper();
                    var vatCoupDisc = ret13.SafeGet(arr[6].SafeChangeType<int?>());
                    return new
                    {
                        Currency = curr,
                        TotalCoupon = arr[1].SafeChangeType<decimal?>(),
                        TotalDiscount = arr[2].SafeChangeType<decimal?>(),
                        PaymentCost = arr[3].SafeChangeType<decimal?>(),
                        ShippingCost = arr[4].SafeChangeType<decimal?>(),
                        VatTotal = arr[5].SafeChangeType<decimal?>(),
                        PaymentMethodId = arr[6].SafeChangeType<int?>(),
                        OrderTotal = arr[7].SafeChangeType<decimal?>(),
                        //TotalHasVat = arr[8].SafeChangeType<decimal?>(),
                        //TotalNotHasVat = arr[9].SafeChangeType<decimal?>(),
                        TotalExclVat = arr[7].SafeChangeType<decimal?>() - arr[5].SafeChangeType<decimal?>()
                                       + (vatCoupDisc.SafeCount() == 0 ? 0 : vatCoupDisc.FirstOrDefault(m => m.Currency == curr).SafeProp(m => m.VatCoupDisc)),
                        PaymentCostExc = arr[11].SafeChangeType<decimal?>(),
                        ShippingCostExc = arr[12].SafeChangeType<decimal?>(),
                        GiftCardSales = arr[13].SafeChangeType<decimal?>(),
                        GiftCardTotal = arr[14].SafeChangeType<decimal?>(),
                        ShippingVat = arr[15].SafeChangeType<decimal?>(),
                        PaymentVat = arr[16].SafeChangeType<decimal?>(),
                        CashTotal = arr[17].SafeChangeType<decimal?>(),
                        CreditCardTotal = arr[18].SafeChangeType<decimal?>(), 
                    };
                }).Select(m =>
                {
                    var spRate = 1;// m.OrderTotal + m.GiftCardTotal + m.GiftCardSales == 0 ? 0 : (m.OrderTotal + m.GiftCardTotal) / (m.OrderTotal + m.GiftCardTotal + m.GiftCardSales);
                    return new { 
                        m.Currency, m.TotalCoupon, m.TotalDiscount, m.PaymentCost, m.ShippingCost, m.VatTotal,
                        m.PaymentMethodId, m.OrderTotal, m.TotalExclVat, m.PaymentCostExc, m.ShippingCostExc, 
                        m.GiftCardSales, GiftCardTotal = m.GiftCardTotal * spRate, m.ShippingVat, m.PaymentVat,
                        CashTotal = m.CashTotal * spRate, CreditCardTotal = m.CreditCardTotal * spRate
                    };
                }).ToList();

            curListTmp.AddRange(curListTmp.Where(m => (m.CreditCardTotal ?? 0) != 0 || (m.CashTotal ?? 0) != 0 || (m.GiftCardTotal ?? 0) != 0).ToList().SelectMany(m =>
            {
                var spRate = 1;//m.OrderTotal + m.GiftCardTotal + m.GiftCardSales == 0 ? 0 : (m.OrderTotal + m.GiftCardTotal) / (m.OrderTotal + m.GiftCardTotal + m.GiftCardSales);
                return new[] { 
                    new { Id = 18, Total = (18 == m.PaymentMethodId ? -1 * m.CreditCardTotal : m.CashTotal) }, 
                    new { Id = 19, Total = (19 == m.PaymentMethodId ? -1 * m.CashTotal : m.CreditCardTotal) }, 
                    new { Id = 20, Total = m.GiftCardTotal },
                    new { Id = (int)m.PaymentMethodId, Total = -1*m.GiftCardTotal }
                }.Select(w => new 
                {
                    m.Currency, TotalCoupon = (decimal?)0, TotalDiscount = (decimal?)0, PaymentCost = (decimal?)0, ShippingCost = (decimal?)0, VatTotal = (decimal?)0,
                    PaymentMethodId = (int?)w.Id,
                    OrderTotal = (decimal?)w.Total,
                    TotalExclVat = (decimal?)0, PaymentCostExc = (decimal?)0, ShippingCostExc = (decimal?)0,
                    GiftCardSales = (decimal?)0, GiftCardTotal = (decimal?)0, ShippingVat = (decimal?)0, PaymentVat = (decimal?)0,
                    CashTotal = (decimal?)0, CreditCardTotal = (decimal?)0
                });
            }));

            var curList = curListTmp.GroupBy(x => x.Currency, (key, items) =>
                {
                    var lst0 = items.ToList();
                    return new
                    {
                        Currency = key,
                        Order = new OrderModel() { Currency = key, Id = -1 },
                        TotalCoupon = lst0.Sum(w => w.TotalCoupon),
                        TotalDiscount = lst0.Sum(w => w.TotalDiscount),
                        PaymentCost = lst0.Sum(w => w.PaymentCost),
                        ShippingCost = lst0.Sum(w => w.ShippingCost),
                        PaymentCostExc = lst0.Sum(w => w.PaymentCostExc),
                        ShippingCostExc = lst0.Sum(w => w.ShippingCostExc),
                        VatTotal = lst0.Sum(w => w.VatTotal),
                        OrderTotal = lst0.Sum(w => w.OrderTotal),
                        GiftCardSales = lst0.Sum(w => w.GiftCardSales),
                        GiftCardTotal = lst0.Sum(w => w.GiftCardTotal),
                        //TotalHasVat = lst0.Sum(w => w.TotalHasVat),
                        //TotalNotHasVat = lst0.Sum(w => w.TotalNotHasVat),
                        TotalExclVat = lst0.Sum(w => w.TotalExclVat),
                        PaymentMethods = lst0.Select(w => new { Id = w.PaymentMethodId, Total = w.OrderTotal })
                            .GroupBy(w => w.Id)
                            .Select(w => new { Id = w.Key, Total = w.Sum(z => z.Total) }).ToList(),
                        Vats = lst0
                            .Select(m => new { Value = m.ShippingVat, Total = m.ShippingCost })
                            .Concat(lst0.Select(m => new { Value = m.PaymentVat, Total = m.PaymentCost }))
                            .GroupBy(m => m.Value)
                            .Select(w => new { Value = w.Key, Total = w.Sum(z => z.Total) }).ToList(),
                        CashTotal = lst0.Sum(w => w.CashTotal),
                        CreditCardTotal = lst0.Sum(w => w.CreditCardTotal),
                    };
                }).ToList();
            
            #endregion

            if (curList.Count != 0)
                lst.AddRange(curList.Select(c =>
                new ReportInvoiceModel()
                {
                    CreatedDate = new ODateTime(DateTime.Now) { Value = null },
                    Currency = c.Currency,
                    OrderTotal = ((decimal?)(c.OrderTotal ?? 0)).ToOMoneyMc(c.Order),
                    //OrderTotalVat = ((decimal?)(c.TotalHasVat ?? 0)).ToOMoneyMc(c.Order),
                    //OrderTotalNoVAT = ((decimal?)(c.TotalNotHasVat ?? 0)).ToOMoneyMc(c.Order), 
                    OrderTotalNoVAT = new OMoneyMc(),
                    DiscountTotal = ((c.TotalCoupon ?? 0) + (c.TotalDiscount ?? 0)).NullIf(x => x == 0).ToOMoneyMc(c.Order),
                    PaymentCost = (c.PaymentCost ?? 0).NullIf(x => x == 0).ToOMoneyMc(c.Order),
                    ShippingCost = (c.ShippingCost ?? 0).NullIf(x => x == 0).ToOMoneyMc(c.Order),
                    GiftCardSales = c.GiftCardSales,
                    PaymentMethods = paymentMethods.Select(p =>
                    {
                        var total = (decimal?)c.PaymentMethods.FirstOrDefault(w => w.Id == p.Id).SafeProp(w => w.Total ?? 0);
                        return new ReportInvoiceModel.PaymentModel()
                        {
                            Id = p.Id,
                            Name = p.Name,
                            Total = (total).ToOMoneyMc(c.Order),
                        };
                    }).ToList(),
                    Vats = vats.Select(v => new ReportInvoiceModel.VatModel()
                    {
                        Id = v.Id,
                        Name = v.Name, Value = v.Value,
                        ShippingCost = c.Vats.FirstOrDefault(m => m.Value == v.Value).SafeProp(m => m.Total) ?? 0,
                        Total = ((decimal?)ret12.FirstOrDefault(z => z.Vat == v.Value && z.Currency.EqualsIgCase(c.Currency)).SafeProp(m => m.TotalSalesWDisc ?? 0)).ToOMoneyMc(c.Order),
                    }).ToList(),
                }));

            #endregion
                       
            #region TotalSummary

            var sumLst = new List<ReportInvoiceSummaryModel>();
            if (totalSummary) sumLst.AddRange(curList.Select(c => new ReportInvoiceSummaryModel()
            {
                Currency = c.Currency,
                Total = ((decimal?)((c.OrderTotal ?? 0) + (c.GiftCardTotal ?? 0) + (c.ShippingCost ?? 0) + (c.PaymentCost ?? 0))).ToOMoneyMc(c.Order),
                //Total = ((decimal?)((c.OrderTotal ?? 0) + (c.ShippingCost ?? 0) + (c.PaymentCost ?? 0) - (c.TotalDiscount ?? 0) - (c.TotalCoupon ?? 0))).ToOMoneyMc(c.Order),
                //TotalHasVat = ((decimal?)(c.TotalHasVat ?? 0)).ToOMoneyMc(c.Order),
                //TotalNotHasVat = ((decimal?)(c.TotalNotHasVat ?? 0)).ToOMoneyMc(c.Order),
                TotalExclVat = ((decimal?)(c.TotalExclVat ?? 0)).ToOMoneyMc(c.Order),
                TotalPayment = ((decimal?)(c.PaymentCost ?? 0)).ToOMoneyMc(c.Order),
                TotalShipping = ((decimal?)(c.ShippingCost ?? 0)).ToOMoneyMc(c.Order),
                TotalPaymentExc = ((decimal?)(c.PaymentCostExc ?? 0)).ToOMoneyMc(c.Order),
                TotalShippingExc = ((decimal?)(c.ShippingCostExc ?? 0)).ToOMoneyMc(c.Order),
                TotalGiftCardSales = ((decimal?)(c.GiftCardSales ?? 0)).ToOMoneyMc(c.Order),
                Vats = vats.Select(v => new ReportInvoiceModel.VatModel()
                {
                    Id = v.Id,
                    Name = v.Name, Value = v.Value,
                    ShippingCost = c.Vats.FirstOrDefault(m => m.Value == v.Value).SafeProp(m => m.Total) ?? 0,
                    Total = ((decimal?)ret12.FirstOrDefault(z => z.Vat == v.Value && z.Currency.EqualsIgCase(c.Currency)).SafeProp(m => m.TotalSalesWDisc ?? 0)).ToOMoneyMc(c.Order),
                }).ToList(),
            }));

            #endregion

            return new System.Tuple<List<ReportInvoiceModel>, List<ReportInvoiceSummaryModel>>(lst, sumLst);
        }

        #endregion

        #region ReportPayment

        public static List<ReportPaymentModel> ReportPayment(IDB db, DateTime? fromDate, DateTime? toDate, string currency, 
            int pageIndex, int pageSize, out int totalRows, string sortField = "Id", SortDirection sortDir = SortDirection.Ascending)
        {
            totalRows = 0;

            if (fromDate == null) return new List<ReportPaymentModel>();

            #region Sql
            
            var hasCurrency = typeof(Domain.Order).GetProperty("Currency") != null;

            var hSel0 = string.Format(@"
            select  {0}, year(invoice.CreatedDate),month(invoice.CreatedDate),ord.PaymentMethod.Id, 
                    sum(case when ord.Type = 1 then ord.VatTotalOri 
                            else ord.VatTotalOri end - ord.VatTotalRes 
                                + case ord.OrderStatus 
                                        when {1} then (ord.PaymentCost*ord.PaymentVat)/(1+ord.PaymentVat) + (ord.ShippingCost*ord.ShippingVat)/(1+ord.ShippingVat) 
                                        when {2} then 0 else 0 end),            
                    sum(case ord.OrderStatus when {1} then ord.OrderTotal - ord.TotalCoupon - ord.TotalDiscount + ord.ShippingCost + ord.PaymentCost - ord.GiftCardTotal - case when ord.SplitPayment > 0 then ord.GiftCardTotalPos else 0 end - ord.GiftCardSales when {2} then ord.OrderTotal else 0 end),
                    count(*),
                    sum(ord.GiftCardTotal + case when ord.SplitPayment > 0 then ord.GiftCardTotalPos else 0 end), 
                    sum(case when (ord.GiftCardTotal + case when ord.SplitPayment > 0 then ord.GiftCardTotalPos else 0 end) > 0 then case when ord.Type = 1 then ord.VatTotalOri else ord.VatTotalAdmOri end - ord.VatTotalRes + case ord.OrderStatus when {1} then (ord.PaymentCost*ord.PaymentVat)/(1+ord.PaymentVat) + (ord.ShippingCost*ord.ShippingVat)/(1+ord.ShippingVat) when {2} then 0 else 0 end else 0 end),
                    sum(case when (ord.GiftCardTotal + case when ord.SplitPayment > 0 then ord.GiftCardTotalPos else 0 end) > 0 then case ord.OrderStatus when {1} then ord.OrderTotal - ord.TotalCoupon - ord.TotalDiscount + ord.ShippingCost + ord.PaymentCost - ord.GiftCardTotal - case when ord.SplitPayment > 0 then ord.GiftCardTotalPos else 0 end - ord.GiftCardSales when {2} then ord.OrderTotal else 0 end else 0 end)                 
                    ",
                    hasCurrency ? "ord.Currency" : "''", OrderStatus.Sent.Val(), OrderStatus.Credit.Val());

            var hSel1 = string.Format(@"
            select  {0}, year(invoice.CreatedDate),month(invoice.CreatedDate),ord.PaymentMethod.Id, 
                    sum(odetail.Quantity*odetail.Vat*
                            case when ord.OrderStatus = {1} 
                                then (odetail.PriceAdm - odetail.Price)*(1 + odetail.Vat) 
                                else odetail.CouponValue + odetail.DiscountValue +
                                        case when ord.OrderTotal = ord.ItemDiscountTotal + (case when ord.Coupon.Id is null then ord.TotalCoupon else 0.0 end) 
                                        then 0.0 
                                        else (odetail.PriceInc - odetail.CouponValue - odetail.DiscountValue)
                                            *(ord.TotalDiscount - ord.ItemDiscountTotal + (case when ord.Coupon.Id is null then 0.0 else ord.TotalCoupon end))
                                            /(ord.OrderTotal - ord.ItemDiscountTotal - (case when ord.Coupon.Id is null then ord.TotalCoupon else 0.0 end)) 
                                        end
                            end/(1 + odetail.Vat))
            ", hasCurrency ? "ord.Currency" : "''", OrderStatus.Credit.Val());

            var hFrom = string.Format(@"
            from {0} as ord join ord.Invoice as invoice  {{0}}
            where invoice.CreatedDate >= '{1:yyyy-MM-dd}' and ord.OrderStatus in ({2}, {3}) {{1}} ", typeof(Domain.Order).FullName, fromDate,
                OrderStatus.Sent.Val(), OrderStatus.Credit.Val());

            if (toDate != null)
                hFrom += string.Format(" and invoice.CreatedDate < '{0:yyyy-MM-dd}' ", toDate.Value.AddDays(1).Date);

            if (!currency.IsNullOrEmpty() && hasCurrency)
                hFrom += string.Format(" and ord.Currency = '{0}' ", currency);

            hFrom += string.Format(" group by {0} year(invoice.CreatedDate),month(invoice.CreatedDate),ord.PaymentMethod.Id ", hasCurrency ? "ord.Currency," : "''");

            #endregion

            #region List
            string hSql0, hSql1;
            var ret1 = GetList<object[]>(db, hSql1 = hSel1 + string.Format(hFrom, " join ord.OrderDetails as odetail ", " and odetail.GC2reditNote is null and (ord.TotalCoupon <> 0 or ord.TotalDiscount <> 0) "))
                .Select(x => new
                {
                    Currency = x[0].SafeChangeType<string>(),
                    Year = x[1].SafeChangeType<int>(),
                    Month = x[2].SafeChangeType<int>(),
                    PaymentId = x[3].SafeChangeType<int>(),
                    TotalVatCoupDisc = x[4].SafeChangeType<decimal?>(),
                }).ToDictionary(x => string.Format("{0}::{1}::{2}::{3}", x.Currency, x.Year, x.Month, x.PaymentId), x => (x.TotalVatCoupDisc ?? 0));

            var tmpRet0 = GetList<object[]>(db, hSql0 = hSel0 + string.Format(hFrom, "", ""))
                .Select(x => new
                {
                    Currency = x[0].SafeChangeType<string>(),
                    Year = x[1].SafeChangeType<int>(),
                    Month = x[2].SafeChangeType<int>(),
                    PaymentId = x[3].SafeChangeType<int>(),
                    TotalVat = x[4].SafeChangeType<decimal?>(),
                    TotalSales = x[5].SafeChangeType<decimal?>(),
                    Count = x[6].SafeChangeType<int>(),
                    TotalSalesGiftcard = x[7].SafeChangeType<decimal?>(),
                    TotalVatGc = x[8].SafeChangeType<decimal?>(),
                    TotalSalesExcGc = x[9].SafeChangeType<decimal?>(),
                }).Select(m => new
                {
                    m.Currency, m.Year, m.Month, m.PaymentId, m.TotalVat, m.TotalSales, m.Count, m.TotalSalesGiftcard,
                    TotalVatGiftcard = (m.TotalSalesGiftcard + m.TotalSalesExcGc) == 0 ? 0 : (m.TotalVatGc * m.TotalSalesGiftcard / (m.TotalSalesGiftcard + m.TotalSalesExcGc)),
                }).ToList();

            //LogHelper.EventLog($"ReportPayment: sql0 = [\r\n{GetSqlString(hSql0,db.GetSession())}\r\n]\r\nsql1 = [\r\n{GetSqlString(hSql1, db.GetSession())}\r\n]");

            tmpRet0.AddRange(tmpRet0.Where(m => (m.TotalSalesGiftcard ?? 0) != 0)
                .GroupBy(m => string.Format("{0}::{1}::{2}", m.Currency, m.Year, m.Month)).ToList().Select(m =>
                {
                    var tmpLst = m.ToList();
                    return new
                    {
                        tmpLst[0].Currency, tmpLst[0].Year, tmpLst[0].Month, PaymentId = 20,
                        TotalVat = (decimal?)tmpLst.Sum(z => z.TotalVatGiftcard ?? 0),
                        TotalSales = (decimal?)tmpLst.Sum(z => z.TotalSalesGiftcard ?? 0),
                        Count = tmpRet0.Sum(z => z.Count), TotalSalesGiftcard = (decimal?) 0m, TotalVatGiftcard = (decimal?) 0m
                    };
                }));

            var ret0 = tmpRet0
                .GroupBy(m => string.Format("{0}::{1}::{2}::{3}", m.Currency, m.Year, m.Month, m.PaymentId)).Select(m =>
                {
                    var tmpLst = m.ToList();
                    return new
                    {
                        tmpLst[0].Currency, tmpLst[0].Year, tmpLst[0].Month, tmpLst[0].PaymentId,
                        TotalVat = (decimal?)tmpLst.Sum(z => z.TotalVat ?? 0),
                        TotalSales = (decimal?)tmpLst.Sum(z => z.TotalSales ?? 0),
                        Count = tmpRet0.Sum(z => z.Count),
                        TotalSalesGiftcard = (decimal?)0m,
                        TotalVatGiftcard = (decimal?)0m
                    };
                }).Select(x =>
                {
                    var vatCoupDisc = ret1.GetSafe(string.Format("{0}::{1}::{2}::{3}", x.Currency, x.Year, x.Month, x.PaymentId), 0);
                    return new { x.Currency, x.Year, x.Month, x.PaymentId, x.Count, x.TotalSales, TotalVat = x.TotalVat - vatCoupDisc };
                }).Where(x => x.TotalSales != 0 || x.TotalVat != 0 /*|| x.Count != 0*/).ToList();

            totalRows = ret0.Count;

            var paymentDic = (db.DataService.GetList<PaymentMethod>(ret0.Select(x => x.PaymentId)) ?? new List<PaymentMethod>())
                .ToDictionary(x => x.Id, x => x.GetName());

            var items = ret0.Select(x =>
            {
                var order = new OrderModel() { Currency = x.Currency, Id = -1 };
                return new ReportPaymentModel()
                {
                    Year = x.Year,
                    Month = x.Month,
                    Currency = (x.Currency ?? "").ToUpper(),
                    PaymentMethodName = paymentDic.SafeGet(x.PaymentId) ?? "",
                    TotalSalesInclVat = x.TotalSales.ToOMoneyMc(order),
                    TotalSalesExclVat = (x.TotalSales - x.TotalVat).ToOMoneyMc(order),
                    TotalVat = x.TotalVat.ToOMoneyMc(order),
                    Orders = x.Count,
                };
            }).ToList();           
            
            #endregion

            #region Sorting

            var asc = sortDir == SortDirection.Ascending;
            switch (sortField)
            {
                case "PaymentMethodName":
                    items = (asc ? items.OrderBy(x => x.PaymentMethodName) : items.OrderByDescending(x => x.PaymentMethodName)).ToList();
                    break;
                case "TotalSalesExclVat":
                    items = (asc ? items.OrderBy(x => x.TotalSalesExclVat) : items.OrderByDescending(x => x.TotalSalesExclVat)).ToList();
                    break;
                case "TotalSalesInclVat":
                    items = (asc ? items.OrderBy(x => x.TotalSalesInclVat) : items.OrderByDescending(x => x.TotalSalesInclVat)).ToList();
                    break;
                case "TotalVat":
                    items = (asc ? items.OrderBy(x => x.TotalVat) : items.OrderByDescending(x => x.TotalVat)).ToList();
                    break;
                case "Orders":
                    items = (asc ? items.OrderBy(x => x.Orders) : items.OrderByDescending(x => x.Orders)).ToList();
                    break;
            }

            #endregion

            if (pageSize != int.MaxValue) items = items.GetPage(pageIndex, pageSize);

            if (ret0.Count != 0)
            {
                var order = new OrderModel() { Currency = ret0[0].Currency, Id = -1 };
                items.Add(new ReportPaymentModel()
                {
                    Currency = ret0[0].Currency,
                    TotalSalesInclVat = ret0.Sum(x => x.TotalSales).ToOMoneyMc(order),
                    TotalSalesExclVat = ret0.Sum(x => x.TotalSales - x.TotalVat).ToOMoneyMc(order),
                    TotalVat = ret0.Sum(x => x.TotalVat).ToOMoneyMc(order),
                    Orders = ret0.Sum(x => x.Count),
                });
            }

            return items;
        }

        #endregion
           
        #region ReportInventory

        public static List<ReportInventoryModel> ReportInventory(IDB db, string langCode, int? categoryid, int? statusid, 
            int? manufacturerId, bool? visibility, string name, bool? searchInfo, bool? reportVariant,
            int pageIndex, int pageSize, out int totalRows, SortDirection sortDirection = SortDirection.Descending, string sortField = "Id",
            string categoryIds = null, string productIds = null, int? productId = null, bool summaryRow = true, 
            int? qtyFrom = null, int? qtyTo = null, bool dropShip = false, int? dropshipCateId = null, int? supplierId = null, bool export = false, bool? isAassortment = null, bool? aassortmentThresholdReach = null)
        {
            totalRows = 0;
            var propProdDropship = typeof(ProductBase).GetProperty("DropshipQty");
            var propVariDropship = typeof(VariantBase).GetProperty("DropshipQty");
            var propProdQty1 = typeof(ProductBase).GetProperty("Quantity1");
            var propProdQty2 = typeof(ProductBase).GetProperty("Quantity2");
            var propVariQty1 = typeof(VariantBase).GetProperty("Quantity1");
            var propVariQty2 = typeof(VariantBase).GetProperty("Quantity2");
            var qty2Enabled = Helper.SettingsBiz.GetSettings().Hidden.SafeInvokeProperty<bool>("Storage2Enabled") && propProdQty2 != null;

            dropShip = dropShip && propProdDropship != null;

            if (/*searchInfo == null || */reportVariant == null) return new List<ReportInventoryModel>();

            if (sortField.InList("Quantity") && dropShip) sortField = "DropshipQty";

            var args = new List<System.Tuple<string, string>>();
            var hSel0 = string.Format(" select prod,lang.Name,{0} ", reportVariant == true ? "vari" : "''");
            var hSel1 = dropShip
                ? (reportVariant == true 
                    ? string.Format(" select sum(case when vari.Id is not  null then isnull(vari.DropshipQty, 0) * isnull(vari.CostPrice, 0) else 0.0 end) ")
                    : string.Format(" select sum(case when isnull(prod.VariantNum, 0) = 0 then isnull(prod.DropshipQty, 0) * isnull(prod.CostPrice, 0) else 0.0 end) "))
                : (reportVariant == true 
                    ? string.Format(" select sum(case when vari.Id is not null then vari.Quantity * isnull(vari.CostPrice, 0) else 0.0 end) ")
                    : string.Format(" select sum(case when isnull(prod.VariantNum, 0) = 0  then prod.Quantity * isnull(prod.CostPrice, 0) else 0.0 end) "));
            var hFrom = string.Format(" from {0} as prod join prod.Languages as lang {1} ", 
                typeof(Domain.Product).FullName, reportVariant == true ? "join prod.Variants as vari" : " {0} ");

            if (categoryid != null) hFrom += " join prod.CategoryProducts as cateProd";

            if (dropshipCateId != null && dropShip) hFrom += " join prod.CategoryProducts as cateProd2";

            hFrom += string.Format(@" where lang.LangCode = '{0}'
            and prod.Type <> {1} and prod.Id > 1 ", langCode, ProductType.Bundle.Val());

            if (reportVariant ?? false)
                hFrom += " and vari.Deleted = 0 ";

            if (visibility != null) hFrom += " and prod.Visibility IN " + (visibility.Value ? "(1,3)" : "(0,2)");

            if (statusid != null)
                if (reportVariant ?? false)
                    hFrom += " and vari.ProductStatus.Id = " + statusid;
                else hFrom += " and prod.ProductStatus.Id = " + statusid;

            if (dropShip)
            {
                if (qtyFrom != null)
                    if (reportVariant ?? false)
                        hFrom += (qtyFrom >= 0 ? " and vari.DropshipQty >= " + qtyFrom : " and vari.BackOrderQty between 1 and " + Math.Abs(qtyFrom ?? 0));
                    else hFrom += (qtyFrom >= 0 ? " and prod.DropshipQty >= " + qtyFrom : " and prod.BackOrderQty between 1 and  " + Math.Abs(qtyFrom ?? 0));

                if (qtyTo != null)
                    if (reportVariant ?? false)
                        hFrom += (qtyTo >= 0 ? " and vari.DropshipQty <= " + qtyTo : " and vari.BackOrderQty >= " + Math.Abs(qtyTo ?? 0));
                    else hFrom += (qtyTo >= 0 ? " and prod.DropshipQty <= " + qtyTo : " and prod.BackOrderQty >= " + Math.Abs(qtyTo ?? 0));

            }
            else { 
                if (qtyFrom != null)
                    if (reportVariant ?? false)
                        hFrom += (qtyFrom >= 0 ? " and vari.Quantity >= " + qtyFrom : " and vari.BackOrderQty between 1 and " + Math.Abs(qtyFrom ?? 0));
                    else hFrom += (qtyFrom >= 0 ? " and prod.Quantity >= " + qtyFrom : " and prod.BackOrderQty between 1 and  " + Math.Abs(qtyFrom ?? 0));

                if (qtyTo != null)
                    if (reportVariant ?? false)
                        hFrom += (qtyTo >= 0 ? " and vari.Quantity <= " + qtyTo : " and vari.BackOrderQty >= " + Math.Abs(qtyTo ?? 0));
                    else hFrom += (qtyTo >= 0 ? " and prod.Quantity <= " + qtyTo : " and prod.BackOrderQty >= " + Math.Abs(qtyTo ?? 0));

            }

            if (categoryid != null) hFrom += " and cateProd.Category.Id = " + categoryid;

            if (dropshipCateId != null)
            {
                if (dropShip) hFrom += " and cateProd2.Category.Id = " + dropshipCateId;
                else hFrom += string.Format(" and not exists (select Id from {0} where Category.Id = {1} and Product.Id = prod.Id)", typeof(CategoryProduct).FullName, dropshipCateId);
            }
            else
            {
                if (dropShip)
                {
                    if (reportVariant ?? false) hFrom += " and vari.DropshipQty is not null ";
                    else hFrom += " and prod.DropshipQty is not null ";
                }
                else
                {
                    if (reportVariant ?? false) hFrom += " and vari.DropshipQty is null ";
                    else hFrom += " and prod.DropshipQty is null ";
                }
            }

            if (manufacturerId != null) hFrom += " and prod.Manufacturer.Id = " + manufacturerId;

            if (supplierId != null) hFrom += " and prod.Supplier.Id = " + supplierId;

            if (!productIds.IsNullOrEmpty() || productId != null)
                hFrom += string.Format(" and prod.Id in ({0})", (productId.ToStringSafe() ?? productIds));

            if (isAassortment != null) 
                hFrom += isAassortment.Value
                    ? string.Format(" and prod.Flags >= {0} and 0 <> (prod.Flags & {0}) ", ProductFlags.Aassortment.Val())
                    : string.Format(" and (prod.Flags < {0} or (prod.Flags > {0} and 0 = (prod.Flags & {0}))) ", ProductFlags.Aassortment.Val());

            if (isAassortment == true && aassortmentThresholdReach != null)
                if (reportVariant ?? false)
                    hFrom += aassortmentThresholdReach.Value
                        ? " and vari.Quantity <= prod.AassortmentThreshold "
                        : " and vari.Quantity > prod.AassortmentThreshold ";
                else
                    hFrom += aassortmentThresholdReach.Value
                        ? string.Format(" and ((isnull(prod.VariantNum, 0) = 0 and prod.Quantity <= prod.AassortmentThreshold) or exists(select Id from {0} as vari2 where vari2.Product.Id = prod.Id and vari2.Quantity <= prod.AassortmentThreshold)) ", typeof(Domain.Variant).FullName)
                        : string.Format(" and ((isnull(prod.VariantNum, 0) = 0 and prod.Quantity > prod.AassortmentThreshold) or exists(select Id from {0} as vari2 where vari2.Product.Id = prod.Id and vari2.Quantity > prod.AassortmentThreshold))", typeof(Domain.Variant).FullName);


            if (!categoryIds.IsNullOrEmpty())
                {
                    var subcates = new List<Category>();
                    var cates = GetList<Category>(db, string.Format("from {0} as cate where cate.Id in ({1})", typeof(Category).FullName, categoryIds));
                    cates.Action(x => x.GetDescendants(subcates));
                    subcates.AddRange(cates);
                    hFrom += string.Format(@" and prod.Id in (
                    select cateProd2.Product.Id from {0} as cateProd2 where cateProd2.Category.Id in ({1})
                )", typeof(Domain.CategoryProduct).FullName, subcates.Count == 0 ? "0" : subcates.Select(x => x.Id).ToString(","));
                }

            if (!string.IsNullOrEmpty(name))
            {
                if (searchInfo ?? false)
                {
                    hFrom += string.Format(@" and (lang.Name like :name or lang.Description like :nameencode or lang.Tags like :name)");
                    args.Add(new System.Tuple<string, string>("nameencode", "%" + name.HtmlEncodeKeyword() + "%"));
                }
                else hFrom += string.Format(@" and lang.Name like :name ");
                args.Add(new System.Tuple<string, string>("name", "%" + name + "%"));
            }

            var hSql = hSel0 + string.Format(hFrom, "");

            //LogErr(new Exception(hSql));

            List<ReportInventoryModel> lst;

            #region List
            
            if (reportVariant ?? false)
            {
                hSql += string.Format(" order by {0} {1}",
                    (sortField == "Name" ? "lang." : (sortField.InList("SKU", "Quantity") ? "vari." : "prod.")) +
                    sortField,
                    GetDir(sortDirection));

                var ret = GetList<object[]>(db, hSql, pageIndex, pageSize, out totalRows, "select count(*) {0}", args.ToArray())
                    .Select(x => new { Product = (Domain.ProductBase)x[0], Variant = (Domain.VariantBase)x[2] })
                    .ToList();

                lst = ret.Select(x => new ReportInventoryModel()
                {
                    Id = x.Product.Id,
                    SKU = x.Variant.SKU,
                    Name = summaryRow ? x.Product.GetName(x.Variant) : x.Variant.GetPropDesc(),
                    VariantId = x.Variant.Id,
                    Location = x.Product.Location,
                    SupplierName = x.Product.Supplier.GetName(),
                    ManufacturerName = x.Product.Manufacturer.GetName(),
                    Quantity = dropShip ? ((int?)propVariDropship.GetValue(x.Variant) ?? 0) : (x.Variant.Quantity > 0 ? x.Variant.Quantity : -1 * x.Variant.BackOrderQty),
                    Quantity1 = qty2Enabled ? (int?)propVariQty1?.GetValue(x.Variant) : null,
                    Quantity2 = qty2Enabled ? (int?)propVariQty2?.GetValue(x.Variant) : null,
                    CostPrice = x.Variant.CostPrice.ToOMoney(true),
                    PriceInc = x.Variant.PriceInc,
                    Total = ((dropShip ? ((int?)propVariDropship.GetValue(x.Variant) ?? 0) : x.Variant.Quantity) * x.Product.CombinedCostPrice(x.Variant)).ToOMoney(true),
                    Visibility = x.Product.Visibility,
                    StatusName = x.Variant.ProductStatus.GetName(),
                    AassortmentThreshold = 0 != (x.Product.Flags & (int)ProductFlags.Aassortment) ? x.Product.AassortmentThreshold : null,
                    VariantActive = x.Variant?.Active,
                }).ToList();
            }
            else
            {
                hSql += string.Format(" order by {0} {1}", (sortField == "Name" ? "lang." : "prod.") + sortField,
                    GetDir(sortDirection));

                var ret = GetList<object[]>(db, hSql, pageIndex, pageSize, out totalRows, "select count(*) {0}", args.ToArray())
                    .Select(x => x[0]).Cast<Eshop.Domain.ProductBase>().ToList();

                lst = ret.Select(x =>
                {
                    var noVar = (x.VariantNum ?? x.Variants.Count) == 0;
                    var total = (noVar ? (dropShip ? ((int?)propProdDropship.GetValue(x) ?? 0) : x.Quantity) * x.CostPrice : null/*x.VariantsFe.Sum(v => v.Quantity*x.CombinedCostPrice(v))*/);
                    return new ReportInventoryModel()
                    {
                        Id = x.Id,
                        SKU = x.SKU,
                        Name = x.GetName(),
                        Location = x.Location,
                        SupplierName = x.Supplier.GetName(),
                        ManufacturerName = x.Manufacturer.GetName(),
                        Quantity = dropShip ? ((int?)propProdDropship.GetValue(x) ?? 0) : (x.Quantity > 0 ? x.Quantity : -1 * x.BackOrderQty),
                        Quantity1 = qty2Enabled ? (int?)propProdQty1?.GetValue(x) : null,
                        Quantity2 = qty2Enabled ? (int?)propProdQty2?.GetValue(x) : null,
                        CostPrice = (noVar /*noVar|| total == 0*/ ? x.CostPrice : null /*total / x.VariantsFe.Sum(v => v.Quantity)*/).ToOMoney(true),
                        PriceInc = x.PriceInc,
                        Total = total.ToOMoney(true),
                        Visibility = x.Visibility,
                        StatusName = x.ProductStatus.GetName(),
                        VariantCount = x.VariantNum ?? 0,
                        AassortmentThreshold = noVar && 0 != (x.Flags & (int)ProductFlags.Aassortment) ? x.AassortmentThreshold : null
                    };
                }).ToList();
            }

            #endregion

            #region SummaryRows

            if (summaryRow) (export ? new[] { " and {0}.BackOrderQty = 0 ", " and {0}.BackOrderQty > 0 " } : new[] { ""}).Action(m =>
            {
                var lstSum = GetList<object>(db, hSel1 + string.Format(hFrom + string.Format( m, reportVariant ?? false ? "vari" : "prod"), (reportVariant ?? false) ? "" : "")) //left join prod.Variants as vari
                    .Select(x => x.SafeChangeType<decimal?>()).ToList();
                if (lstSum.Count != 0) lst.Add(new ReportInventoryModel() { Total = lstSum.FirstOrDefault() ?? 0 });
            });

            #endregion

            return lst.GetLastQtyLog(db);
        }

        #endregion

        #region ReportProductDashboard
        
        public static System.Tuple<ReportDashboardCateStatsModel, ReportDashboardProdStatsModel> ReportProductDashboard(IDB db)
        {
            var hSqlC = string.Format(@"
            select cate.Visibility,count(*)
            from {0} as cate
            group by cate.Visibility ", typeof(Domain.Category).FullName);

            var retC = GetList<object[]>(db, hSqlC)
                .Select(arr => new { Visibility = arr[0].SafeChangeType<int>(), Count = arr[1].SafeChangeType<int>() })
                .ToList();

            var cateRet = new ReportDashboardCateStatsModel()
            {
                Total = retC.Sum(x => x.Count),
                ActiveWebCount = retC.Where(x => (x.Visibility & 1) != 0).Sum(x => x.Count),
                ActivePosCount = retC.Where(x => (x.Visibility & 2) != 0).Sum(x => x.Count),
                InactiveWebCount = retC.Where(x => (x.Visibility & 1) == 0).Sum(x => x.Count),
                InactivePosCount = retC.Where(x => (x.Visibility & 2) == 0).Sum(x => x.Count),
            };

            var hSqlP = string.Format(@"
            select prod.Visibility,prod.ProductStatus.Id,count(*),prod.Type
            from {0} as prod
            group by prod.Visibility,prod.ProductStatus.Id,prod.Type ", typeof(Domain.Product).FullName);

            var retP = GetList<object[]>(db, hSqlP)
                .Select(arr => new { Visibility = arr[0].SafeChangeType<int>(), ProductStatusId = arr[1].SafeChangeType<int>(), Count = arr[2].SafeChangeType<int>(),Type = arr[3].SafeChangeType<int>() })
                .ToList();

            var ids = retP.Select(x => x.ProductStatusId).ToList();
            var statuses = db.DataService.GetList<Domain.Status>(ids) ?? new List<Domain.Status>();

            var retStatus = retP.Join(statuses, r => r.ProductStatusId, p => p.Id, (r, p) => new
            {
                Status = Mapper.Map<Domain.Status, StatusModel>(p),
                r.Count, r.Visibility,r.Type
            }).ToList();

            var prodRet = new ReportDashboardProdStatsModel()
            {
                Total = retP.Where(x => x.Type == (int)ProductType.Normal).Sum(x => x.Count),
                ActivePos = retP.Where(x => x.Type == (int)ProductType.Normal).Where(x => (x.Visibility & 2) != 0).Sum(x => x.Count),
                InactivePos = retP.Where(x => x.Type == (int)ProductType.Normal).Where(x => (x.Visibility & 2) == 0).Sum(x => x.Count),
                ActiveWeb = retP.Where(x => x.Type == (int)ProductType.Normal).Where(x => (x.Visibility & 1) != 0).Sum(x => x.Count),
                InactiveWeb = retP.Where(x => x.Type == (int)ProductType.Normal).Where(x => (x.Visibility & 1) == 0).Sum(x => x.Count),

                TotalBundle = retP.Where(x=>x.Type == (int)ProductType.Bundle).Sum(x => x.Count),
                ActiveBundlePos = retP.Where(x => x.Type == (int)ProductType.Bundle).Where(x => (x.Visibility & 2) != 0).Sum(x => x.Count),
                InactiveBundlePos = retP.Where(x => x.Type == (int)ProductType.Bundle).Where(x => (x.Visibility & 2) == 0).Sum(x => x.Count),
                ActiveBundleWeb = retP.Where(x => x.Type == (int)ProductType.Bundle).Where(x => (x.Visibility & 1) != 0).Sum(x => x.Count),
                InactiveBundleWeb = retP.Where(x => x.Type == (int)ProductType.Bundle).Where(x => (x.Visibility & 1) == 0).Sum(x => x.Count),

                Statuses = retStatus.GroupBy(x => x.Status.Id, (key, items) =>
                {
                    var lst = items.ToList();
                    return new ReportDashboardProdStatsModel.StatusModel()
                    {
                        Id = key,
                        Name = lst.First().Status.Name,
                        ActiveCount = lst.Where(x => x.Type == (int)ProductType.Normal).Where(x => (x.Visibility & 1) != 0).Sum(z => z.Count),
                        InactiveCount = lst.Where(x => x.Type == (int)ProductType.Normal).Where(x => (x.Visibility & 1) == 0).Sum(z => z.Count),

                        ActiveBundleCount = lst.Where(x => x.Type == (int)ProductType.Bundle).Where(x => (x.Visibility & 1) != 0).Sum(z => z.Count),
                        InactiveBundleCount = lst.Where(x => x.Type == (int)ProductType.Bundle).Where(x => (x.Visibility & 1) == 0).Sum(z => z.Count),
                    };
                }).ToList()
            };

            return new System.Tuple<ReportDashboardCateStatsModel, ReportDashboardProdStatsModel>(cateRet, prodRet);
        }
        
        #endregion

        #region ReportCustomerDashboard

        public static ReportDashboardCustStatsModel ReportCustomerDashboard(IDB db)
        {
            var retC = GetList<object>(db, string.Format("select count(*) from {0}", typeof(Domain.Customer).FullName))
                .Select(x => x.SafeChangeType<int>())
                .ToList();

            var retG = GetList<object[]>(db, string.Format("select c2Grp.Group.Id, count(*) from {0} as c2Grp group by c2Grp.Group.Id",
                        typeof (Domain.CustomerCGroup).FullName))
                    .Select(x => new { GroupId = x[0].SafeChangeType<int>(), Count = x[1].SafeChangeType<int>() })
                    .ToList();

            return new ReportDashboardCustStatsModel()
            {
                Total = retC.Count == 0 ? 0 : retC[0],
                Groups = CustGroupMgr.GetAll(db).Select(x => new ReportDashboardCustStatsModel.GroupModel()
                {
                    Id = x.Id,
                    Name = x.Name,
                    Count = retG.FirstOrDefault(z => z.GroupId == x.Id).SafeProp(w => w.Count)
                }).ToList()
            };
        } 
        
        #endregion

        #region ReportOrderDashboardChart

        public static List<dynamic> ReportOrderDashboardChart(IDB db, DateTime fromDate, DateTime toDate, bool hourly = false, int? type = null, bool weekly = false, OrderType? orderType = null)
        {
            var hasCurrency = typeof(Domain.Order).GetProperty("Currency") != null;

            var hSql = string.Format(@"
            select  year(ord.ReportDate), month(ord.ReportDate), day(ord.ReportDate),
                    sum(case ord.OrderStatus when {3} then ord.OrderTotal - ord.TotalCoupon - ord.TotalDiscount + ord.ShippingCost + ord.PaymentCost - ord.GiftCardSales when {4} then ord.OrderTotal else 0 end {{0}}) {6}        
            from {0} as ord left join ord.Invoice inv
            where ord.ReportDate >= '{1:yyyy-MM-dd}' and ord.ReportDate < '{2:yyyy-MM-dd}' {5} {7}
            group by year(ord.ReportDate), month(ord.ReportDate), day(ord.ReportDate) {6} ",
                typeof(Domain.Order).FullName, fromDate, toDate.AddDays(1).Date, OrderStatus.Sent.Val(), OrderStatus.Credit.Val(),
                type != null ? (" and ord.Type = " + type) : "", hourly ? ", hour(ord.ReportDate)" : "", 
                orderType == null ? "" : " and ord.Type = " + orderType.Value.Val());

            var days = new List<DateTime>();

            for (var i = fromDate.Date; i <= toDate.Date; i = i.AddDays(1))
            {
                if (hourly) for (var k = 0; k < 24; k++) days.Add(i.AddHours(k));
                else days.Add(i);
            }

            var lst = GetList<object[]>(db, string.Format(hSql, hasCurrency ? "/isnull(ord.ExchangeRate,1)" : "")).Select(arr => new
            {
                Date = new DateTime(arr[0].SafeChangeType<int>(), arr[1].SafeChangeType<int>(), arr[2].SafeChangeType<int>(), arr.Length > 4 ? arr[4].SafeChangeType<int>() : 0, 0, 0),
                TotalSales = arr[3].SafeChangeType<decimal>(),
            });

            if (hourly) { 
                var ret = days.Select(x => new { Date = x, x.Hour, TotalSales = lst.FirstOrDefault(w => w.Date == x).SafeProp(z => z.TotalSales) })
                    .Where(m => (m.Hour >= 7 && m.Hour <= 21) || m.TotalSales != 0m);

                return !weekly
                    ? ret.Select(m => new { m.Date.Hour, m.TotalSales }.ToExpando()).Cast<dynamic>().ToList()
                    : ret.GroupBy(m => m.Date.Date, (date, lst2) => new { Date = date, Items = lst2.Select(m => new { m.Date.Hour, m.TotalSales }) })
                        .Select(m => (dynamic) m.ToExpando()).ToList();
            }

            return days.Select(x => new { x.Year, x.Month, x.Day, TotalSales = lst.FirstOrDefault(w => w.Date == x.Date).SafeProp(z => z.TotalSales) }.ToExpando())
                .Cast<dynamic>().ToList();
        } 

        #endregion

        #region ReportOrderDashboardStat

        public static ReportDashboardOrderStatsModel ReportOrderDashboardStat(IDB db)
        {
            const string keyYearTotalSales = "_CurrentYearTotalSales", keyYearTotalSalesWoo = "_CurrentYearTotalSalesWoo", keyYearTotalSalesShip = "_CurrentYearTotalSalesShip", keyYearTotalSalesPay = "_CurrentYearTotalSalesPay", keyYearTotalSalesCpos = "_CurrentYearTotalSalesCpos", keyYearTotalSalesGift = "_CurrentYearTotalSalesGift", keyYearTotalSalesGiftN = "_CurrentYearTotalSalesGiftN", keyYearTotalCount = "_CurrentYearTotalCount", keyYearTotalCountCpos = "_CurrentYearTotalCountCpos", keyYearTotalCountGift = "_CurrentYearTotalCountGift", keyYearTotalCountGiftN = "_CurrentYearTotalCountGiftN";
            const string keyMonthTotalSales = "_CurrentMonthTotalSales", keyMonthTotalSalesWoo = "_CurrentMonthTotalSalesWoo", keyMonthTotalSalesShip = "_CurrentMonthTotalSalesShip", keyMonthTotalSalesPay = "_CurrentMonthTotalSalesPay", keyMonthTotalSalesCpos = "_CurrentMonthTotalSalesCpos", keyMonthTotalSalesGift = "_CurrentMonthTotalSalesGift", keyMonthTotalSalesGiftN = "_CurrentMonthTotalSalesGiftN", keyMonthTotalCount = "_CurrentMonthTotalCount", keyMonthTotalCountCpos = "_CurrentMonthTotalCountCpos", keyMonthTotalCountGift = "_CurrentMonthTotalCountGift", keyMonthTotalCountGiftN = "_CurrentMonthTotalCountGiftN";
            const string keyWeekTotalSales = "_CurrentWeekTotalSales", keyWeekTotalSalesWoo = "_CurrentWeekTotalSalesWoo", keyWeekTotalSalesShip = "_CurrentWeekTotalSalesShip", keyWeekTotalSalesPay = "_CurrentWeekTotalSalesPay", keyWeekTotalSalesCpos = "_CurrentWeekTotalSalesCpos", keyWeekTotalSalesGift = "_CurrentWeekTotalSalesGift", keyWeekTotalSalesGiftN = "_CurrentWeekTotalSalesGiftN", keyWeekTotalCount = "_CurrentWeekTotalCount", keyWeekTotalCountCpos = "_CurrentWeekTotalCountCpos", keyWeekTotalCountGift = "_CurrentWeekTotalCountGift", keyWeekTotalCountGiftN = "_CurrentWeekTotalCountGiftN";
            const string keyDayTotalSales = "_CurrentDayTotalSales", keyDayTotalSalesWoo = "_CurrentDayTotalSalesWoo", keyDayTotalSalesShip = "_CurrentDayTotalSalesShip", keyDayTotalSalesPay = "_CurrentDayTotalSalesPay", keyDayTotalSalesCpos = "_CurrentDayTotalSalesCpos", keyDayTotalSalesGift = "_CurrentDayTotalSalesGift", keyDayTotalSalesGiftN = "_CurrentDayTotalSalesGiftN", keyDayTotalCount = "_CurrentDayTotalCount", keyDayTotalCountCpos = "_CurrentDayTotalCountCpos", keyDayTotalCountGift = "_CurrentDayTotalCountGift", keyDayTotalCountGiftN = "_CurrentDayTotalCountGiftN";

            var result = new Dictionary<string, MobiAppReport>()
            {
                {keyYearTotalSales, null}, {keyYearTotalSalesWoo, null},{keyYearTotalSalesShip, null},{keyYearTotalSalesPay, null}, {keyYearTotalSalesCpos, null}, {keyYearTotalSalesGift, null}, {keyYearTotalSalesGiftN, null}, {keyYearTotalCount, null}, {keyYearTotalCountCpos, null}, {keyYearTotalCountGift, null}, {keyYearTotalCountGiftN, null},
                {keyMonthTotalSales, null},{keyMonthTotalSalesWoo, null},{keyMonthTotalSalesShip, null},{keyMonthTotalSalesPay, null}, {keyMonthTotalSalesCpos, null}, {keyMonthTotalSalesGift, null}, {keyMonthTotalSalesGiftN, null}, {keyMonthTotalCount, null}, {keyMonthTotalCountCpos, null}, {keyMonthTotalCountGift, null}, {keyMonthTotalCountGiftN, null},
                {keyWeekTotalSales, null}, {keyWeekTotalSalesWoo, null}, {keyWeekTotalSalesShip, null},{keyWeekTotalSalesPay, null},{keyWeekTotalSalesCpos, null}, {keyWeekTotalSalesGift, null}, {keyWeekTotalSalesGiftN, null}, {keyWeekTotalCount, null}, {keyWeekTotalCountCpos, null}, {keyWeekTotalCountGift, null}, {keyWeekTotalCountGiftN, null},
                {keyDayTotalSales, null}, {keyDayTotalSalesWoo, null}, {keyDayTotalSalesShip, null},{keyDayTotalSalesPay, null},{keyDayTotalSalesCpos, null}, {keyDayTotalSalesGift, null}, {keyDayTotalSalesGiftN, null}, {keyDayTotalCount, null}, {keyDayTotalCountCpos, null}, {keyDayTotalCountGift, null}, {keyDayTotalCountGiftN, null},
            };

            var now = DateTime.Now;
            var mbReports = GetList<MobiAppReport>(db, string.Format("from {0} where Year = 1 and Month = 1 and Type not like '_CposSemiYear%' ", typeof(MobiAppReport).FullName));
            var updLst = new List<MobiAppReport>();
            var todayIncStatusNew = db.DataService.GetObject<Setting>(0, "Name", "Hidden.ReportDashboardOrderStatsIncludeStatusNew").SafeProp(m=>m.Value.InList("True"));

            result.Keys.ToList().Action(x => result[x] = new MobiAppReport() {Type = x, DateMin = DateTime.MinValue, Timestamp = now});
 
            foreach (var itm in mbReports)
            {
                result[itm.Type] = itm;

                if (itm.Timestamp <= now) itm.Value = null;
            }

            var hasCurrency = typeof(Domain.Order).GetProperty("Currency") != null;

            var hSql = string.Format(@"
            select  count(*),
                    sum(case  
                        when ord.OrderStatus in ({1},{3},{5},{6},{8}) then ord.OrderTotal - ord.TotalCoupon - ord.TotalDiscount + ord.ShippingCost + ord.PaymentCost - ord.GiftCardSales
                        when ord.OrderStatus = {2} then ord.OrderTotal  else 0 end {4}),
                    sum(case  
                        when ord.OrderStatus in ({1},{3},{5},{6},{8}) and ord.Type = {7} then ord.OrderTotal - ord.TotalCoupon - ord.TotalDiscount + ord.ShippingCost + ord.PaymentCost - ord.GiftCardSales
                        when ord.OrderStatus = {2} and ord.Type = {7} then ord.OrderTotal else 0 end {4}),
                    sum(case when ord.Type = {7} then 1 else 0 end),    
                    sum(case  
                        when ord.OrderStatus in ({1},{3},{5},{6},{8}) and ord.GiftCardSales <> 0 then ord.GiftCardSales
                        when ord.OrderStatus = {2} and ord.GiftCardSales <> 0 then 0 else 0 end {4}),
                    sum(case when ord.GiftCardSales <> 0 then 1 else 0 end),    
                    sum(case  
                        when ord.OrderStatus in ({1},{3},{5},{6},{8}) and ord.GiftCardTotal + ord.GiftCardTotalPos <> 0 then ord.GiftCardTotal + ord.GiftCardTotalPos
                        when ord.OrderStatus = {2} and ord.GiftCardTotal + ord.GiftCardTotalPos <> 0 then 0 else 0 end {4}),
                    sum(case when ord.GiftCardTotal + ord.GiftCardTotalPos <> 0 then 1 else 0 end),
                    sum(case  
                        when ord.OrderStatus in ({1},{3},{5},{6},{8}) then ord.ShippingCost
                        when ord.OrderStatus = {2} then ord.ShippingCost  else 0 end {4}), 
                    sum(case  
                        when ord.OrderStatus in ({1},{3},{5},{6},{8}) then ord.PaymentCost
                        when ord.OrderStatus = {2} then ord.PaymentCost  else 0 end {4})  
            from {0} as ord left join ord.Invoice inv  
            where isnull(inv.CreatedDate, ord.CreatedDate) >= '{{0:yyyy-MM-dd}}' and isnull(inv.CreatedDate, ord.CreatedDate) < '{{1:yyyy-MM-dd}}'
            and ord.OrderStatus in ({{2}})", typeof(Domain.Order).FullName, OrderStatus.Sent.Val(), OrderStatus.Credit.Val(),
                OrderStatus.New.Val(), hasCurrency ? "/isnull(ord.ExchangeRate,1)" : "", OrderStatus.PayBeforeDelivery.Val(), OrderStatus.Processing.Val(), OrderType.Pos.Val(), OrderStatus.RestOrder.Val());

            /*  var orderTotal = m.GetOrderTotal(false);
                  var ratio = orderTotal - m.GiftCardSales + m.DepositTotal == 0 
                    ? 0 
                    : (orderTotal - m.GiftCardSales + m.DepositTotal - m.TotalDiscount + m.ItemDiscountTotal 
                        - (m.Coupon != null && !m.Coupon.DiscountType.InList(CouponType.PercentAndFreeShipping) ? m.TotalCoupon : 0) 
                        - 0) / (orderTotal - m.GiftCardSales + m.DepositTotal);
             */

            #region hSqlWc0   
            var settings = Eshop.Helper.SettingsBiz.GetSettings();
            var hSqlWc0 = string.Format(@"
            select  sum(case  
                        when ord.OrderStatus in ({1},{3},{5},{6},{8}) then ord.OrderTotalExcVat * (
                                case when ord.OrderTotalIncVat + ord.DepositTotal = 0 then 0 
                                else (ord.OrderTotalIncVat + ord.DepositTotal - ord.TotalDiscount + ord.ItemDiscountTotal - ord.TotalCoupon2 - 0) / (ord.OrderTotalIncVat + ord.DepositTotal) end
                            ) - ord.TotalDiscount + ord.ItemDiscountTotal - ord.TotalCoupon2
                        when ord.OrderStatus = {2} then 0  else 0 end {4})    
            from (
                select  ord.Id, ord.OrderStatus, ord.ExchangeRate, ord.OrderTotal, ord.TotalCoupon, ord.TotalDiscount, ord.GiftCardSales, ord.DepositTotal, ord.ItemDiscountTotal, 
                        sum(case when od.Product.Id != {10} and od.GC2reditNote is null then od.FinalPrice * od.Quantity / (1 + od.Vat) else 0 end) as OrderTotalExcVat,
                        sum(case when od.Product.Id != {10} and od.GC2reditNote is null then od.FinalPrice * od.Quantity else 0 end) as OrderTotalIncVat,
                        case when coup.DiscountType <> {9} then ord.TotalCoupon else 0.0 end as TotalCoupon2
                from {0} as ord left join ord.Invoice inv join ord.OrderDetails as od left join ord.Coupon as coup 
                where isnull(inv.CreatedDate, ord.CreatedDate) >= '{{0:yyyy-MM-dd}}' and isnull(inv.CreatedDate, ord.CreatedDate) < '{{1:yyyy-MM-dd}}'
                and ord.OrderStatus in ({{2}})
                group by ord.Id, ord.OrderStatus, ord.ExchangeRate, ord.OrderTotal, ord.TotalCoupon, ord.TotalDiscount, ord.GiftCardSales, ord.DepositTotal, ord.TotalDiscount, ord.ItemDiscountTotal, coup.DiscountType 
            ) as ord ", typeof(Domain.Order).FullName, OrderStatus.Sent.Val(), OrderStatus.Credit.Val(),
                OrderStatus.New.Val(), hasCurrency ? "/isnull(ord.ExchangeRate,1)" : "", OrderStatus.PayBeforeDelivery.Val(), OrderStatus.Processing.Val(), 
                OrderType.Pos.Val(), OrderStatus.RestOrder.Val(), CouponType.PercentAndFreeShipping.Val(), settings.Hidden.GiftCardProductId);
            
            //LogHelper.EventLog($"reportMgr: sqlWc0aa [{GetSqlString(string.Format(hSqlWc0, new DateTime(now.Year, now.Month, 1), now.AddDays(1), OrderStatus.Sent.Val() + "," + OrderStatus.Credit.Val()), db.GetSession())}]");

            hSqlWc0 = string.Format(@"
            select  sum(case  
                        when ord.OrderStatus in ({1},{3},{5},{6},{8}) then ord.OrderTotalExcVat * (
                                case when ord.OrderTotalIncVat + ord.DepositTotal = 0 then 0 
                                else (ord.OrderTotalIncVat + ord.DepositTotal - ord.TotalDiscount + ord.ItemDiscountTotal - ord.TotalCoupon2 - 0) / (ord.OrderTotalIncVat + ord.DepositTotal) end
                            ) - ord.TotalDiscount + ord.ItemDiscountTotal - ord.TotalCoupon2
                        when ord.OrderStatus = {2} then 0  else 0 end {4})     
            from (
                select order0_.Id, order0_.OrderStatus, order0_.ExchangeRate, 
                    (order0_.OrderTotalFE - order0_.OrderTotalREST) as OrderTotal, 
                    (order0_.TotalCouponFE - order0_.TotalCouponREST) as TotalCoupon, 
                    (order0_.TotalDiscountFE - order0_.TotalDiscountREST) as TotalDiscount, order0_.GiftCardSales, 0 as DepositTotal, order0_.ItemDiscountTotal, 
                    sum(case when orderdetai2_.ProductId != {10} and orderdetai2_.GC2reditNote is null then orderdetai2_.FinalPrice*(orderdetai2_.Quantity-orderdetai2_.RestQty)/(1+orderdetai2_.Vat) else 0 end) as OrderTotalExcVat, 
                    sum(case when orderdetai2_.ProductId != {10} and orderdetai2_.GC2reditNote is null then orderdetai2_.FinalPrice*(orderdetai2_.Quantity-orderdetai2_.RestQty) else 0 end) as OrderTotalIncVat, 
                    case when coupon3_.DiscountType<>5 then (order0_.TotalCouponFE - order0_.TotalCouponREST) else 0.0 end as TotalCoupon2 
                from eshop.Orders order0_ left outer join eshop.Invoices invoice1_ on order0_.InvoiceId=invoice1_.Id 
	                inner join eshop.OrderDetails orderdetai2_ on order0_.Id=orderdetai2_.OrderId 
	                left outer join eshop.Coupons coupon3_ on order0_.CouponId=coupon3_.Id 
                where isnull(invoice1_.CreatedDate, order0_.CreatedDate)>='{{0:yyyy-MM-dd}}' 
                and isnull(invoice1_.CreatedDate, order0_.CreatedDate)<'{{1:yyyy-MM-dd}}' 
                and (order0_.OrderStatus in ({{2}})) 
                group by order0_.Id , order0_.OrderStatus , order0_.ExchangeRate , (order0_.OrderTotalFE - order0_.OrderTotalREST) , (order0_.TotalCouponFE - order0_.TotalCouponREST) , (order0_.TotalDiscountFE - order0_.TotalDiscountREST) , order0_.GiftCardSales , (order0_.TotalDiscountFE - order0_.TotalDiscountREST) , order0_.ItemDiscountTotal, coupon3_.DiscountType
           ) as ord ", null, OrderStatus.Sent.Val(), OrderStatus.Credit.Val(),
                OrderStatus.New.Val(), hasCurrency ? "/isnull(ord.ExchangeRate,1)" : "", OrderStatus.PayBeforeDelivery.Val(), OrderStatus.Processing.Val(), OrderType.Pos.Val(), OrderStatus.RestOrder.Val(), CouponType.PercentAndFreeShipping.Val(), settings.Hidden.GiftCardProductId);

            #endregion

            #region hSqlWc1
            var hSqlWc1 = string.Format(@"
            select  sum((ord.OrderTotal * case when ord.FinalTotal2 + 0*ord.GiftCardTotal - ord.GiftCardSales <=0 or ord.VatTotal<=0 then 1 else (ord.FinalTotal2 + 0*ord.GiftCardTotal - ord.GiftCardSales - ord.VatTotal - ord.ShippingCost)/(ord.FinalTotal2 + 0*ord.GiftCardTotal - ord.GiftCardSales) end) {4})    
            from (
            
                select ord.OrderStatus, ord.ExchangeRate, ord.OrderTotal, creditOwner.OrderTotal as OrderTotal2, creditOwner.FinalTotal as FinalTotal2, creditOwner.PaymentCost, creditOwner.ShippingCost, creditOwner.TotalCoupon, creditOwner.TotalDiscount, creditOwner.GiftCardSales, 
                        sum(case when od.Product.Id != {5} and od.GC2reditNote is null then od.FinalPrice * od.Quantity * od.Vat / (1 + od.Vat) else 0 end) as VatTotal
                from {0} as ord left join ord.Invoice inv, {1} as od, {0} as creditOwner  
                where creditOwner.ReportDate >= '{{0:yyyy-MM-dd}}' and creditOwner.ReportDate < '{{1:yyyy-MM-dd}}'
                and ord.OrderStatus in ({2}) and creditOwner.Id = ord.Credited and od.Order.Id = ord.Credited
                and creditOwner.OrderTotal + creditOwner.PaymentCost + creditOwner.ShippingCost > 0
                group by ord.Id, ord.OrderStatus, ord.ExchangeRate, ord.Credited, ord.OrderTotal, creditOwner.PaymentCost, creditOwner.ShippingCost, creditOwner.OrderTotal, creditOwner.FinalTotal, creditOwner.TotalCoupon, creditOwner.TotalDiscount, creditOwner.GiftCardSales, creditOwner.GiftCardTotal 
             ) as ord
            where ord.FinalTotal2 + 0*ord.GiftCardTotal - ord.GiftCardSales <> 0 ", typeof(Domain.Order).FullName, typeof(Domain.OrderDetail).FullName, OrderStatus.Credit.Val(),
                null, hasCurrency ? "/isnull(ord.ExchangeRate,1)" : "", settings.Hidden.GiftCardProductId);

            hSqlWc1 = string.Format(@"
            select  sum((ord.OrderTotal * case when ord.FinalTotal2 + 0*ord.GiftCardTotal - ord.GiftCardSales <=0 or ord.VatTotal<=0 then 1 else (ord.FinalTotal2 + 0*ord.GiftCardTotal - ord.GiftCardSales - ord.VatTotal - ord.ShippingCost)/(ord.FinalTotal2 + 0*ord.GiftCardTotal - ord.GiftCardSales) end) {4})    
            from (
                select order0_.Id , order0_.OrderStatus, order0_.ExchangeRate,order3_.GiftCardSales, order3_.GiftCardTotal,
                    order3_.PaymentCostFE as PaymentCost, order3_.ShippingCostFE as ShippingCost,
                    (order0_.OrderTotalFE - order0_.OrderTotalREST) as OrderTotal, 
                    (order3_.OrderTotalFE - order3_.OrderTotalREST) as OrderTotal2,  
                    order3_.FinalTotalFE as FinalTotal2,  
                    (order3_.TotalCouponFE - order3_.TotalCouponREST) as TotalCoupon, 
                    (order3_.TotalDiscountFE - order3_.TotalDiscountREST) as TotalDiscount, 
                    sum(case when orderdetai2_.ProductId != {5} and orderdetai2_.GC2reditNote is null then orderdetai2_.FinalPrice*orderdetai2_.Quantity*orderdetai2_.Vat/(1+orderdetai2_.Vat) else 0 end) as VatTotal
                from eshop.Orders order0_, eshop.OrderDetails orderdetai2_, eshop.Orders order3_ 
                where order3_.ReportDate >= '{{0:yyyy-MM-dd}}' 
                and order3_.ReportDate < '{{1:yyyy-MM-dd}}' 
                and (order0_.OrderStatus in ({2}))
                and order3_.Id=order0_.Credited and orderdetai2_.OrderId=order0_.Credited 
                group by order0_.Id , order0_.OrderStatus , order0_.ExchangeRate , order0_.Credited, order3_.PaymentCostFE, order3_.ShippingCostFE,  (order0_.OrderTotalFE - order0_.OrderTotalREST) , (order3_.OrderTotalFE - order3_.OrderTotalREST) , (order3_.TotalCouponFE - order3_.TotalCouponREST) , (order3_.TotalDiscountFE - order3_.TotalDiscountREST) , order3_.GiftCardSales, order3_.FinalTotalFE, order3_.GiftCardTotal
            ) as ord
            where ord.FinalTotal2 + 0*ord.GiftCardTotal - ord.GiftCardSales <> 0 ", typeof(Domain.Order).FullName, typeof(Domain.OrderDetail).FullName, OrderStatus.Credit.Val(),
                            null, hasCurrency ? "/isnull(ord.ExchangeRate,1)" : "", settings.Hidden.GiftCardProductId);
            #endregion

            if (result[keyYearTotalSales].Value == null || result[keyYearTotalSalesWoo].Value == null || result[keyYearTotalSalesShip].Value == null || result[keyYearTotalSalesPay].Value == null || result[keyYearTotalSalesCpos].Value == null || result[keyYearTotalSalesGift].Value == null || result[keyYearTotalSalesGiftN].Value == null || result[keyYearTotalCount].Value == null || result[keyYearTotalCountCpos].Value == null || result[keyYearTotalCountGift].Value == null || result[keyYearTotalCountGiftN].Value == null)
                GetList<object[]>(db, string.Format(hSql, new DateTime(now.Year, 1, 1), now.AddDays(1),
                    OrderStatus.Sent.Val() + "," + OrderStatus.Credit.Val()))
                    .Action(arr =>
                    {
                        //LogHelper.EventLog($"reportMgr: sqlWc1 [{(string.Format(hSqlWc1, new DateTime(now.Year, now.Month, 1), now.AddDays(1), OrderStatus.Sent.Val() + "," + OrderStatus.Credit.Val()), db.GetSession())}]");

                        var retWc0 = db.GetSession().CreateSQLQuery(string.Format(hSqlWc0, new DateTime(now.Year, 1, 1), now.AddDays(1), OrderStatus.Sent.Val() + "," + OrderStatus.Credit.Val())).List<decimal?>().FirstOrDefault() ?? 0;
                        var retWc1 = db.GetSession().CreateSQLQuery(string.Format(hSqlWc1, new DateTime(now.Year, 1, 1), now.AddDays(1))).List<decimal?>().FirstOrDefault() ?? 0;

                        result[keyYearTotalCount].Value = arr[0].SafeChangeType<int>();
                        result[keyYearTotalSales].Value = arr[1].SafeChangeType<decimal?>() ?? 0;
                        result[keyYearTotalSalesCpos].Value = arr[2].SafeChangeType<decimal?>() ?? 0;
                        result[keyYearTotalCountCpos].Value = arr[3].SafeChangeType<int?>() ?? 0;
                        result[keyYearTotalSalesGift].Value = arr[4].SafeChangeType<decimal?>() ?? 0;
                        result[keyYearTotalCountGift].Value = arr[5].SafeChangeType<int?>() ?? 0;
                        result[keyYearTotalSalesGiftN].Value = arr[6].SafeChangeType<decimal?>() ?? 0;
                        result[keyYearTotalCountGiftN].Value = arr[7].SafeChangeType<int?>() ?? 0;
                        result[keyYearTotalSalesShip].Value = arr[8].SafeChangeType<decimal?>() ?? 0;
                        result[keyYearTotalSalesPay].Value = arr[9].SafeChangeType<decimal?>() ?? 0;
                        result[keyYearTotalSalesWoo].Value = retWc0 + retWc1;

                        result[keyYearTotalCountGiftN].Timestamp = result[keyYearTotalCountGift].Timestamp = result[keyYearTotalCountCpos].Timestamp = result[keyYearTotalCount].Timestamp = result[keyYearTotalSales].Timestamp
                            = result[keyYearTotalSalesCpos].Timestamp = result[keyYearTotalSalesGiftN].Timestamp = result[keyYearTotalSalesGift].Timestamp = now.Date.AddYears(1).AddDays(1 - now.DayOfYear);

                        updLst.Add(result[keyYearTotalCount]);
                        updLst.Add(result[keyYearTotalSales]);
                        updLst.Add(result[keyYearTotalSalesCpos]);
                        updLst.Add(result[keyYearTotalCountCpos]);
                        updLst.Add(result[keyYearTotalSalesGift]);
                        updLst.Add(result[keyYearTotalCountGift]);
                        updLst.Add(result[keyYearTotalSalesGiftN]);
                        updLst.Add(result[keyYearTotalCountGiftN]);
                        updLst.Add(result[keyYearTotalSalesWoo]);
                        updLst.Add(result[keyYearTotalSalesShip]);
                        updLst.Add(result[keyYearTotalSalesPay]);
                    });

            if (result[keyMonthTotalSales].Value == null || result[keyMonthTotalSalesWoo].Value == null || result[keyMonthTotalSalesShip].Value == null || result[keyMonthTotalSalesPay].Value == null || result[keyMonthTotalSalesCpos].Value == null || result[keyMonthTotalSalesGift].Value == null || result[keyMonthTotalSalesGiftN].Value == null || result[keyMonthTotalCount].Value == null || result[keyMonthTotalCountCpos].Value == null || result[keyMonthTotalCountGift].Value == null || result[keyMonthTotalCountGiftN].Value == null)
                GetList<object[]>(db, string.Format(hSql, new DateTime(now.Year, now.Month, 1), now.AddDays(1),
                    OrderStatus.Sent.Val() + "," + OrderStatus.Credit.Val()))
                    .Action(arr =>
                    {
                        var retWc0 = db.GetSession().CreateSQLQuery(string.Format(hSqlWc0, new DateTime(now.Year, now.Month, 1), now.AddDays(1), OrderStatus.Sent.Val() + "," + OrderStatus.Credit.Val())).List<decimal?>().FirstOrDefault() ?? 0;
                        var retWc1 = db.GetSession().CreateSQLQuery(string.Format(hSqlWc1, new DateTime(now.Year, now.Month, 1), now.AddDays(1))).List<decimal?>().FirstOrDefault() ?? 0;

                        result[keyMonthTotalCount].Value = arr[0].SafeChangeType<int>();
                        result[keyMonthTotalSales].Value = arr[1].SafeChangeType<decimal?>() ?? 0;
                        result[keyMonthTotalSalesCpos].Value = arr[2].SafeChangeType<decimal?>() ?? 0;
                        result[keyMonthTotalCountCpos].Value = arr[3].SafeChangeType<int?>() ?? 0;
                        result[keyMonthTotalSalesGift].Value = arr[4].SafeChangeType<decimal?>() ?? 0;
                        result[keyMonthTotalCountGift].Value = arr[5].SafeChangeType<int?>() ?? 0;
                        result[keyMonthTotalSalesGiftN].Value = arr[6].SafeChangeType<decimal?>() ?? 0;
                        result[keyMonthTotalCountGiftN].Value = arr[7].SafeChangeType<int?>() ?? 0;
                        result[keyMonthTotalSalesShip].Value = arr[8].SafeChangeType<decimal?>() ?? 0;
                        result[keyMonthTotalSalesPay].Value = arr[9].SafeChangeType<decimal?>() ?? 0;
                        result[keyMonthTotalSalesWoo].Value = retWc0 + retWc1;

                        result[keyMonthTotalCountGiftN].Timestamp = result[keyMonthTotalCountGift].Timestamp = result[keyMonthTotalCountCpos].Timestamp = result[keyMonthTotalCount].Timestamp = result[keyMonthTotalSales].Timestamp
                            = result[keyMonthTotalSalesCpos].Timestamp = result[keyMonthTotalSalesGiftN].Timestamp = result[keyMonthTotalSalesGift].Timestamp = now.Date.AddMonths(1).AddDays(1 - now.Day);
                        
                        //LogHelper.EventLog($"reportMgr: sql [{GetSqlString(string.Format(hSql, new DateTime(now.Year, now.Month, 1), now.AddDays(1),OrderStatus.Sent.Val() + "," + OrderStatus.Credit.Val()), db.GetSession())}]");
                        //LogHelper.EventLog($"reportMgr: sqlWc0 [{(string.Format(hSqlWc0, new DateTime(now.Year, now.Month, 1), now.AddDays(1), OrderStatus.Sent.Val() + "," + OrderStatus.Credit.Val()), db.GetSession())}]");
                        //LogHelper.EventLog($"reportMgr: sqlWc1 [{(string.Format(hSqlWc1, new DateTime(now.Year, now.Month, 1), now.AddDays(1)), db.GetSession())}]");

                        updLst.Add(result[keyMonthTotalCount]);
                        updLst.Add(result[keyMonthTotalSales]);
                        updLst.Add(result[keyMonthTotalSalesCpos]);
                        updLst.Add(result[keyMonthTotalCountCpos]);
                        updLst.Add(result[keyMonthTotalSalesGift]);
                        updLst.Add(result[keyMonthTotalCountGift]);
                        updLst.Add(result[keyMonthTotalSalesGiftN]);
                        updLst.Add(result[keyMonthTotalCountGiftN]);
                        updLst.Add(result[keyMonthTotalSalesWoo]);
                        updLst.Add(result[keyMonthTotalSalesShip]);
                        updLst.Add(result[keyMonthTotalSalesPay]);
                    });

            if (result[keyWeekTotalSales].Value == null || result[keyWeekTotalSalesWoo].Value == null || result[keyWeekTotalSalesShip].Value == null || result[keyWeekTotalSalesPay].Value == null || result[keyWeekTotalSalesCpos].Value == null || result[keyWeekTotalSalesGift].Value == null || result[keyWeekTotalSalesGiftN].Value == null || result[keyWeekTotalCount].Value == null || result[keyWeekTotalCountCpos].Value == null || result[keyWeekTotalCountGift].Value == null || result[keyWeekTotalCountGiftN].Value == null)
                GetList<object[]>(db,
                    string.Format(hSql, now.Date.AddDays(-1*now.DayOfWeek.ToDayOffset()), now.AddDays(1),
                        OrderStatus.Sent.Val() + "," + OrderStatus.Credit.Val()))
                    .Action(arr =>
                    {
                        var retWc0 = db.GetSession().CreateSQLQuery(string.Format(hSqlWc0, now.Date.AddDays(-1 * now.DayOfWeek.ToDayOffset()), now.AddDays(1), OrderStatus.Sent.Val() + "," + OrderStatus.Credit.Val())).List<decimal?>().FirstOrDefault() ?? 0;
                        var retWc1 = db.GetSession().CreateSQLQuery(string.Format(hSqlWc1, now.Date.AddDays(-1 * now.DayOfWeek.ToDayOffset()), now.AddDays(1))).List<decimal?>().FirstOrDefault() ?? 0;
                        
                        //LogHelper.EventLog($"reportMgr: sql [{GetSqlString(string.Format(hSql, now.Date.AddDays(-1 * now.DayOfWeek.ToDayOffset()), now.AddDays(1),OrderStatus.Sent.Val() + "," + OrderStatus.Credit.Val()), db.GetSession())}]");

                        result[keyWeekTotalCount].Value = arr[0].SafeChangeType<int>();
                        result[keyWeekTotalSales].Value = arr[1].SafeChangeType<decimal?>() ?? 0;
                        result[keyWeekTotalSalesCpos].Value = arr[2].SafeChangeType<decimal?>() ?? 0;
                        result[keyWeekTotalCountCpos].Value = arr[3].SafeChangeType<int?>() ?? 0;
                        result[keyWeekTotalSalesGift].Value = arr[4].SafeChangeType<decimal?>() ?? 0;
                        result[keyWeekTotalCountGift].Value = arr[5].SafeChangeType<int?>() ?? 0;
                        result[keyWeekTotalSalesGiftN].Value = arr[6].SafeChangeType<decimal?>() ?? 0;
                        result[keyWeekTotalCountGiftN].Value = arr[7].SafeChangeType<int?>() ?? 0;
                        result[keyWeekTotalSalesShip].Value = arr[8].SafeChangeType<decimal?>() ?? 0;
                        result[keyWeekTotalSalesPay].Value = arr[9].SafeChangeType<decimal?>() ?? 0;
                        result[keyWeekTotalSalesWoo].Value = retWc0 + retWc1;

                        result[keyWeekTotalCountGiftN].Timestamp = result[keyWeekTotalCountGift].Timestamp = result[keyWeekTotalCountCpos].Timestamp = result[keyWeekTotalCount].Timestamp = result[keyWeekTotalSales].Timestamp
                            = result[keyWeekTotalSalesGift].Timestamp = result[keyWeekTotalSalesGiftN].Timestamp = result[keyWeekTotalSalesCpos].Timestamp = now.Date.AddDays(new[] { 1, 7, 6, 5, 4, 3, 2 }[(int)now.Date.DayOfWeek]);

                        updLst.Add(result[keyWeekTotalCount]);
                        updLst.Add(result[keyWeekTotalSales]);
                        updLst.Add(result[keyWeekTotalSalesCpos]);
                        updLst.Add(result[keyWeekTotalCountCpos]);
                        updLst.Add(result[keyWeekTotalSalesGift]);
                        updLst.Add(result[keyWeekTotalCountGift]);
                        updLst.Add(result[keyWeekTotalSalesGiftN]);
                        updLst.Add(result[keyWeekTotalCountGiftN]);
                        updLst.Add(result[keyWeekTotalSalesWoo]);
                        updLst.Add(result[keyWeekTotalSalesShip]);
                        updLst.Add(result[keyWeekTotalSalesPay]);
                    });

            if (result[keyDayTotalSales].Value == null || result[keyDayTotalSalesWoo].Value == null || result[keyDayTotalSalesShip].Value == null || result[keyDayTotalSalesPay].Value == null || result[keyDayTotalSalesCpos].Value == null || result[keyDayTotalSalesGift].Value == null || result[keyDayTotalSalesGiftN].Value == null || result[keyDayTotalCount].Value == null || result[keyDayTotalCountCpos].Value == null || result[keyDayTotalCountGift].Value == null || result[keyDayTotalCountGiftN].Value == null)
                GetList<object[]>(db, string.Format(hSql, now.Date, now.AddDays(1),
                    OrderStatus.Sent.Val() + "," + OrderStatus.Credit.Val() + (todayIncStatusNew ? $", {OrderStatus.New.Val()}" : "") /*+ "," + OrderStatus.New.Val() + "," + OrderStatus.PayBeforeDelivery.Val() + "," + OrderStatus.Processing.Val() + "," + OrderStatus.RestOrder.Val()*/))
                    .Action(arr =>
                    {
                        var retWc0 = db.GetSession().CreateSQLQuery(string.Format(hSqlWc0, now.Date, now.AddDays(1), OrderStatus.Sent.Val() + "," + OrderStatus.Credit.Val() + (todayIncStatusNew ? $", {OrderStatus.New.Val()}" : ""))).List<decimal?>().FirstOrDefault() ?? 0;
                        var retWc1 = db.GetSession().CreateSQLQuery(string.Format(hSqlWc1, now.Date, now.AddDays(1))).List<decimal?>().FirstOrDefault() ?? 0;

                        result[keyDayTotalCount].Value = arr[0].SafeChangeType<int>();
                        result[keyDayTotalSales].Value = arr[1].SafeChangeType<decimal?>() ?? 0;
                        result[keyDayTotalSalesCpos].Value = arr[2].SafeChangeType<decimal?>() ?? 0;
                        result[keyDayTotalCountCpos].Value = arr[3].SafeChangeType<int?>() ?? 0;
                        result[keyDayTotalSalesGift].Value = arr[4].SafeChangeType<decimal?>() ?? 0;
                        result[keyDayTotalCountGift].Value = arr[5].SafeChangeType<int?>() ?? 0;
                        result[keyDayTotalSalesGiftN].Value = arr[6].SafeChangeType<decimal?>() ?? 0;
                        result[keyDayTotalCountGiftN].Value = arr[7].SafeChangeType<int?>() ?? 0;
                        result[keyDayTotalSalesShip].Value = arr[8].SafeChangeType<decimal?>() ?? 0;
                        result[keyDayTotalSalesPay].Value = arr[9].SafeChangeType<decimal?>() ?? 0;
                        result[keyDayTotalSalesWoo].Value = retWc0 + retWc1;

                        result[keyDayTotalCountGiftN].Timestamp = result[keyDayTotalCountGift].Timestamp = result[keyDayTotalCountCpos].Timestamp = result[keyDayTotalCount].Timestamp = result[keyDayTotalSales].Timestamp
                            = result[keyDayTotalSalesGiftN].Timestamp = result[keyDayTotalSalesGift].Timestamp = result[keyDayTotalSalesCpos].Timestamp = now.Date.AddDays(1);

                        updLst.Add(result[keyDayTotalCount]);
                        updLst.Add(result[keyDayTotalSales]);
                        updLst.Add(result[keyDayTotalSalesCpos]);
                        updLst.Add(result[keyDayTotalCountCpos]);
                        updLst.Add(result[keyDayTotalSalesGift]);
                        updLst.Add(result[keyDayTotalCountGift]);
                        updLst.Add(result[keyDayTotalSalesGiftN]);
                        updLst.Add(result[keyDayTotalCountGiftN]);
                        updLst.Add(result[keyDayTotalSalesWoo]);
                        updLst.Add(result[keyDayTotalSalesShip]);
                        updLst.Add(result[keyDayTotalSalesPay]);
                    });

            if (updLst.Count != 0) Report.ModExtensions.SaveOrUpdate(db, updLst);

            return new ReportDashboardOrderStatsModel()
            {
                YearTotalSales = result[keyYearTotalSales].Value,
                YearTotalSalesWoo = result[keyYearTotalSalesWoo].Value,
                YearTotalSalesShip = result[keyYearTotalSalesShip].Value,
                YearTotalSalesPay = result[keyYearTotalSalesPay].Value,
                YearTotalSalesCpos = result[keyYearTotalSalesCpos].Value,
                YearTotalSalesGift = result[keyYearTotalSalesGift].Value,
                YearTotalSalesGiftN = result[keyYearTotalSalesGiftN].Value,
                YearTotalCount = (int?)result[keyYearTotalCount].Value,
                YearTotalCountCpos = (int?)result[keyYearTotalCountCpos].Value,
                YearTotalCountGift = (int?)result[keyYearTotalCountGift].Value,
                YearTotalCountGiftN = (int?)result[keyYearTotalCountGiftN].Value,
                MonthTotalSales = result[keyMonthTotalSales].Value,
                MonthTotalSalesWoo = result[keyMonthTotalSalesWoo].Value,
                MonthTotalSalesShip = result[keyMonthTotalSalesShip].Value,
                MonthTotalSalesPay = result[keyMonthTotalSalesPay].Value,
                MonthTotalSalesCpos = result[keyMonthTotalSalesCpos].Value,
                MonthTotalSalesGift = result[keyMonthTotalSalesGift].Value,
                MonthTotalSalesGiftN = result[keyMonthTotalSalesGiftN].Value,
                MonthTotalCount = (int?)result[keyMonthTotalCount].Value,
                MonthTotalCountCpos = (int?)result[keyMonthTotalCountCpos].Value,
                MonthTotalCountGift = (int?)result[keyMonthTotalCountGift].Value,
                MonthTotalCountGiftN = (int?)result[keyMonthTotalCountGiftN].Value,
                WeekTotalSales = result[keyWeekTotalSales].Value,
                WeekTotalSalesWoo = result[keyWeekTotalSalesWoo].Value,
                WeekTotalSalesShip = result[keyWeekTotalSalesShip].Value,
                WeekTotalSalesPay = result[keyWeekTotalSalesPay].Value,
                WeekTotalSalesCpos = result[keyWeekTotalSalesCpos].Value,
                WeekTotalSalesGift = result[keyWeekTotalSalesGift].Value,
                WeekTotalSalesGiftN = result[keyWeekTotalSalesGiftN].Value,
                WeekTotalCount = (int?)result[keyWeekTotalCount].Value,
                WeekTotalCountCpos = (int?)result[keyWeekTotalCountCpos].Value,
                WeekTotalCountGift = (int?)result[keyWeekTotalCountGift].Value,
                WeekTotalCountGiftN = (int?)result[keyWeekTotalCountGiftN].Value,
                DayTotalSales = result[keyDayTotalSales].Value,
                DayTotalSalesWoo = result[keyDayTotalSalesWoo].Value,
                DayTotalSalesShip = result[keyDayTotalSalesShip].Value,
                DayTotalSalesPay = result[keyDayTotalSalesPay].Value,
                DayTotalSalesCpos = result[keyDayTotalSalesCpos].Value,
                DayTotalSalesGift = result[keyDayTotalSalesGift].Value,
                DayTotalSalesGiftN = result[keyDayTotalSalesGiftN].Value,
                DayTotalCount = (int?)result[keyDayTotalCount].Value,
                DayTotalCountCpos = (int?)result[keyDayTotalCountCpos].Value,
                DayTotalCountGift = (int?)result[keyDayTotalCountGift].Value,
                DayTotalCountGiftN = (int?)result[keyDayTotalCountGiftN].Value,
            };

        }
        
        public static List<dynamic> ReportOrderDashboardStatCpos(IDB db)
        {
            const string keySemiYear0TotalSales = "_CposSemiYear0TotalSales", keySemiYear0TotalCount = "_CposSemiYear0TotalCount";
            const string keySemiYear1TotalSales = "_CposSemiYear1TotalSales", keySemiYear1TotalCount = "_CposSemiYear1TotalCount";
            const string keySemiYear2TotalSales = "_CposSemiYear2TotalSales", keySemiYear2TotalCount = "_CposSemiYear2TotalCount";
            const string keySemiYear3TotalSales = "_CposSemiYear3TotalSales", keySemiYear3TotalCount = "_CposSemiYear3TotalCount";
            const string keySemiYear4TotalSales = "_CposSemiYear4TotalSales", keySemiYear4TotalCount = "_CposSemiYear4TotalCount";
            const string keySemiYear5TotalSales = "_CposSemiYear5TotalSales", keySemiYear5TotalCount = "_CposSemiYear5TotalCount";

            var result = new Dictionary<string, MobiAppReport>()
            {
                {keySemiYear0TotalSales, null}, {keySemiYear0TotalCount, null}, {keySemiYear1TotalSales, null}, {keySemiYear1TotalCount, null},  
                {keySemiYear2TotalSales, null}, {keySemiYear2TotalCount, null}, {keySemiYear3TotalSales, null}, {keySemiYear3TotalCount, null},
                {keySemiYear4TotalSales, null}, {keySemiYear4TotalCount, null}, {keySemiYear5TotalSales, null}, {keySemiYear5TotalCount, null},
            };


            var now = DateTime.Now;
            var mbReports = GetList<MobiAppReport>(db, string.Format("from {0} where Year = 1 and Month = 1 and Type like '_CposSemiYear%' ", typeof(MobiAppReport).FullName));

            result.Keys.ToList().Action(x => result[x] = new MobiAppReport() { Type = x, DateMin = DateTime.MinValue, Timestamp = now });

            foreach (var itm in mbReports)
            {
                result[itm.Type] = itm;

                if (itm.Timestamp <= now) itm.Value = null;
            }

            if (result.Keys.All(m => result[m].Value != null)) goto LB_END;

            result.Keys.Action(m => result[m].Value = 0);

            var hasCurrency = typeof(Domain.Order).GetProperty("Currency") != null;
            
            var hSql = string.Format(@"
            select  case when odetail.Product.Id <> 1 then odetail.CategoryId else isnull(odetail.CategoryId, 2) end, count(*),
                    sum((1 - case when ord.OrderTotal = ord.ItemDiscountTotal then 0.0 else (ord.TotalDiscount - ord.ItemDiscountTotal) / (ord.OrderTotal - ord.ItemDiscountTotal) end) * odetail.FinalPrice * odetail.Quantity {3})          
            from {0} as ord join ord.OrderDetails as odetail
            where ord.ReportDate >= '{4:yyyy-MM-dd}' and ord.ReportDate < '{5:yyyy-MM-dd}' and ord.OrderStatus in ({1},{2}) and odetail.GC2reditNote is null 
            group by case when odetail.Product.Id <> 1 then odetail.CategoryId else isnull(odetail.CategoryId, 2) end
            order by sum((1 - case when ord.OrderTotal = ord.ItemDiscountTotal then 0.0 else (ord.TotalDiscount - ord.ItemDiscountTotal) / (ord.OrderTotal - ord.ItemDiscountTotal) end) * odetail.FinalPrice * odetail.Quantity {3}) desc ", 
                typeof (Domain.Order).FullName, OrderStatus.Sent.Val(), OrderStatus.Credit.Val(), hasCurrency ? "/isnull(ord.ExchangeRate,1)" : "",
                now.AddMonths(-6), now.AddDays(1));

            Action<MobiAppReport, decimal?, int?> fUpd = (obj, val, refid) =>
            {
                obj.Value = val ?? 0; obj.RefId = refid;

                obj.Timestamp = now.Date.AddDays(1);
            };

            var lst = GetList<object[]>(db, hSql);
            for (var i = 0; i < 5 && i < lst.Count; i++)
            {
                var cateid = lst[i][0].SafeChangeType<int?>();
                fUpd(result[string.Format("_CposSemiYear{0}TotalCount", i)], lst[i][1].SafeChangeType<decimal?>(), cateid);
                fUpd(result[string.Format("_CposSemiYear{0}TotalSales", i)], lst[i][2].SafeChangeType<int>(), cateid);
            }

            fUpd(result["_CposSemiYear5TotalCount"],lst.Where((itm, idx) => idx > 4).Sum(m => m[1].SafeChangeType<decimal?>() ?? 0), 0);
            fUpd(result["_CposSemiYear5TotalSales"], lst.Where((itm, idx) => idx > 4).Sum(m => m[2].SafeChangeType<int>()), 0);

            Report.ModExtensions.SaveOrUpdate(db, result.Values.ToList());

        LB_END:
            Func<int?, string> fCateName = id =>
            {
                if (id == null) return "Uncategorized";

                switch (id)
                {
                    case 0:
                        return "Other";
                    case 1:
                        return "Gift Card Cate Name".ModLocalize("GAVEKORT/TILGODE LAPP"); //CPos;
                    case 2:
                        return Product.DAL.ProductMgr.GetDom(db, 1).GetName();
                    default:
                        return CategoryMgr.GetDom(db, id.Value).GetName();
                }
            };

            return new[] {0, 1, 2, 3, 4, 5}.Select(i => new
            {
                TotalCount = result[string.Format("_CposSemiYear{0}TotalCount", i)],
                TotalSales = result[string.Format("_CposSemiYear{0}TotalSales", i)],
            }).Select(m => new
            {
                CategoryId = m.TotalSales.RefId,
                CategoryName = fCateName(m.TotalSales.RefId),
                TotalSales = m.TotalSales.Value,
                TotalCount = m.TotalCount.Value,
            }).Where(m => m.TotalCount != 0 || m.CategoryId == 0).Cast<dynamic>().ToList();
        } 
           
        #endregion

        #region GetOrderRecents

        public static List<Eshop.Models.OrderModel> GetOrderRecents(IDB db, byte? orderStatus, int pageIndex, int pageSize, int? type = null)
        {
            int total;
            var hSql = string.Format(@"
            select ord
            from {0} as ord 
            where 1 = 1 {1} {2}
            order by ord.CreatedDate desc ",
               typeof(Domain.Order).FullName, orderStatus != null ? " and ord.OrderStatus = " + orderStatus : "", type == null ? "" : " and ord.Type = " + type);

            var ret = GetList<Domain.Order>(db, hSql, pageIndex, pageSize, out total, null);

            return Mapper.Map<List<Domain.Order>, List<Eshop.Models.OrderModel>>(ret).Action(m =>
            {
                var raw = m.GetRaw();

                if (raw.GiftCardTotal != 0) 
                    m.FinalTotal = m.FinalTotal.Value + raw.GiftCardTotal;
            });
        } 
        
        #endregion

        #region ReportSales
        /// <param name="type">greater than 0 ? TotalSales : TotalCost</param>
        public static List<MonthlyReport> ReportSales(IDB db, int fromYear, int fromMonth, int toYear,
            int toMonth, byte? type = null)
        {
            var fromDate = new DateTime(fromYear, fromMonth, 1);
            var toDate = new DateTime(toYear, toMonth, 1).AddMonths(1);
            var stype = (sbyte?)type;
            var rptType = stype == null || stype == 0
                ? (stype == null ? 1 : -1) * (int)ReportType.TotalMonthlySales
                : (stype > 0 ? 1 : -1) * (Math.Abs(stype.Value).InList(OrderType.Pos) ? (int)ReportType.CposMonthlySales : (int)ReportType.MonthlySales);

            var hSql = string.Format(@" 
            select rpt from {0} as rpt 
            where rpt.Date >= '{1:yyyy-MM-dd}' 
            and rpt.Date < '{2:yyyy-MM-dd}' {3}
            order by rpt.Date", typeof(MonthlyReport).FullName, fromDate, toDate, " and rpt.Type = " + rptType);

            var lst = GetList<MonthlyReport>(db, hSql);

            for (var d = fromDate; d < toDate; d = d.AddMonths(1))
                if (lst.All(x => x.Year != d.Year || x.Month != d.Month))
                    lst.Add(new MonthlyReport() { Type = rptType, Year = d.Year, Month = d.Month, Date = d });

            lst = lst.OrderBy(x => x.Date).ToList();
            var nilLst = lst.Where(x => x.Value == null).ToList();

            if (nilLst.Count != 0)
            {
                const StringSplitOptions splitOpt = StringSplitOptions.RemoveEmptyEntries;
                var keyStr = lst.Select(x => string.Format("[{0}]", x.Year * 100 + x.Month)).ToString(",");
                var ranges = keyStr.Split(lst
                    .Where(x => x.Value != null)
                    .Select(x => string.Format("[{0}]", x.Year * 100 + x.Month))
                    .ToArray(), splitOpt)
                    .Select(x => x.Trim(new[] { ',' }))
                    .Where(x => x.Length > 0)
                    .Select(x => x.Split(new[] { ',' }, splitOpt).Select(w => int.Parse(w.Trim('[', ']'))).ToArray())
                    .Where(x => x.Length > 0).ToList();

                foreach (var range in ranges)
                {
                    var dFrom = new DateTime(range.First() / 100, range.First() % 100, 1);
                    var dTo = new DateTime(range.Last() / 100, range.Last() % 100, 1).AddMonths(1).AddDays(-1);
                    var rpt = ReportSales(db, dFrom, dTo, type);
                    foreach (var itm in rpt)
                    {
                        int year = ((object)itm.Year).SafeChangeType<int>(), month = ((object)itm.Month).SafeChangeType<int>();
                        var val = ((object)itm.TotalSales).SafeChangeType<decimal>();

                        nilLst.Where(x => x.Year == year && x.Month == month).Action(x => x.Value = val);
                    }
                }

                nilLst.Where(x => x.Value == null).Action(x => x.Value = 0);

                Report.ModExtensions.SaveOrUpdate(db, nilLst);
            }

            return lst;
        }
        
        #endregion

        #region ReportZ

        public static List<ZReportModel> ReportZ(IDB db, int? id, DateTime? fromDate, DateTime? toDate, int pageIndex, int pageSize, 
            out int totalRows, SortDirection sortDirection = SortDirection.Descending, string sortField = "Id")
        {
            if (toDate != null) toDate = toDate.Value.AddDays(1);

            var hSql = string.Format(@"select rpt from {0} as rpt  ", typeof(Domain.ZReport).FullName);

            if (id != null) hSql += " where rpt.ReportId = " + id;
            else hSql += string.Format(" where rpt.ReportDate >= '{0:yyyy-MM-dd}' ", fromDate);

            if (toDate != null)
                hSql += string.Format(" and rpt.ReportDate < '{0:yyyy-MM-dd}' ", toDate.Value.Date);

            if (sortField == "Id") sortField = "ReportId";

            hSql += string.Format(" order by {0} {1}", "rpt." + sortField, GetDir(sortDirection));

            var ret = GetList<ZReport>(db, hSql, pageIndex, pageSize, out totalRows);

            return Mapper.Map<List<ZReport>, List<ZReportModel>>(ret);
        }

        #endregion

        #region ReportRecurOrder

        public static List<ReportRecurOrderModel> ReportRecurOrder(IDB db, int? months, int pageIndex, int pageSize, out int totalRows)
        {
            totalRows = 0;

            if (months == null) return new List<ReportRecurOrderModel>();
 
            var hSql = string.Format(@"
            select recur from {0} as recur join recur.Order as ord
            where recur.Status = {1} ", typeof(RecurOrder).FullName, RecurOrderStatus.Active.Val());

            if (months != null)
                hSql += string.Format(@" 
                and recur.NextRunning >= '{0:yyyy-MM-dd}' 
                and recur.NextRunning < '{1:yyyy-MM-dd}' ", DateTime.Now, DateTime.Now.AddMonths(months ?? 0).AddDays(1).Date);

            hSql += string.Format(" order by recur.NextRunning asc ");

            var ret = GetList<RecurOrder>(db, hSql, pageIndex, pageSize, out totalRows);

            OrderMgr.BindStats(db, ret);

            return Mapper.Map<List<RecurOrder>, List<ReportRecurOrderModel>>(ret);
        }

        #endregion

        #region ReportZT
        public static List<ZTreportModel> ReportZT(IDB db, DateTime? fromDate, DateTime? toDate, byte? type = null, bool sumRow = false)
        {
            if (toDate != null) toDate = toDate.Value.AddDays(1);

            var qIds = GetList<int>(db, string.Format(@"
            select Id from {1} 
            where OrderStatus in ({4}, {5})
            and Id in (
                select RefId from {0} where CreatedDate between '{2:yyyy-MM-dd}' and '{3:yyyy-MM-dd}'
            )", typeof(DelayQueue).FullName, typeof(Domain.Order).FullName, fromDate.Value, toDate ?? DateTime.Now.AddDays(1), OrderStatus.Sent.Val(), OrderStatus.Credit.Val()));

            if(qIds.Count != 0) 
                ReportMgr.ReportInvoice(db, null, null, null, 1, int.MaxValue, out _, orderIds: qIds).Item1.ToList().Save(db);
            
            #region hSqlTotal3
            var hSqlTotal3 = string.Format(@"
            select rpt, rpa
            from {0} as rpt join rpt.OrderRptPays as rpa 
            where rpa.PaymentMethod.Id = 19
            and rpt.ReportDate >= '{1:yyyy-MM-dd}'", typeof(OrderRpt).FullName, fromDate.Value);

            if (toDate != null)
                hSqlTotal3 += string.Format(" and rpt.ReportDate < '{0:yyyy-MM-dd}' ", toDate.Value);

            if ((type ?? 0) != 0)
                hSqlTotal3 += string.Format(" and rpt.Type = {0} ", type);

            #endregion

            #region hSqlTotal3GcSaleNoReturn
            var hSqlTotal3GcSale = string.Format(@"
            select rpt, rpa
            from {0} as rpt join rpt.OrderRptPays as rpa 
            where rpa.GiftcardSales > 0 and rpa.PaymentMethod.Id <> 23
            and rpt.ReportDate >= '{1:yyyy-MM-dd}'", typeof(OrderRpt).FullName, fromDate.Value);

            if (toDate != null)
                hSqlTotal3GcSale += string.Format(" and rpt.ReportDate < '{0:yyyy-MM-dd}' ", toDate.Value);

            if ((type ?? 0) != 0)
                hSqlTotal3GcSale += string.Format(" and rpt.Type = {0} ", type);

            #endregion
            
            #region hSqlTotal2
            var hSqlTotal2 = string.Format(@"
            select  rpt.ReportYear, rpt.ReportMonth, rpt.ReportDay, rpt.Type, rpt.CashRegisterId,
                    sum(case when rpt.Credited is null then 0 else 1 end)
            from {0} as rpt
            where rpt.ReportDate >= '{1:yyyy-MM-dd}'", typeof(OrderRpt).FullName, fromDate.Value);

            if (toDate != null)
                hSqlTotal2 += string.Format(" and rpt.ReportDate < '{0:yyyy-MM-dd}' ", toDate.Value);

            if ((type ?? 0) != 0)
                hSqlTotal2 += string.Format(" and rpt.Type = {0} ", type);

            hSqlTotal2 += string.Format(@"
            group by rpt.ReportYear, rpt.ReportMonth, rpt.ReportDay, rpt.Type, rpt.CashRegisterId");
            #endregion

            #region hSqlTotal
            var hSqlTotal = string.Format(@"
            select  rpt.ReportYear, rpt.ReportMonth, rpt.ReportDay, rpa.PaymentMethod.Id, rpt.Type, rpt.CashRegisterId,
                    sum(rpa.Total), sum(case when rpt.OrderTotalExcl + rpt.VatTotal = 0.0 then rpt.VatTotal else (rpt.VatTotal * rpa.Total)/(rpt.OrderTotalExcl + rpt.VatTotal) end), 
                    case when rpt.Credited is null then 0 else 1 end,
                    sum(case when rpt.OrderTotalExcl + rpt.VatTotal = 0.0 then rpt.GiftcardSales else (rpt.GiftcardSales * rpa.Total)/(rpt.OrderTotalExcl + rpt.VatTotal) end),
                    sum(case when rpt.Credited is null then 0 else 1 end),
                    sum(case when rpa.PaymentMethod.Id = 23 then rpa.Total else 0 end)
            from {0} as rpt join rpt.OrderRptPays as rpa 
            where rpt.ReportDate >= '{1:yyyy-MM-dd}'", typeof(OrderRpt).FullName, fromDate.Value);

            if (toDate != null)
                hSqlTotal += string.Format(" and rpt.ReportDate < '{0:yyyy-MM-dd}' ", toDate.Value);

            if ((type ?? 0) != 0)
                hSqlTotal += string.Format(" and rpt.Type = {0} ", type);

            hSqlTotal += string.Format(@"
            group by rpt.ReportYear, rpt.ReportMonth, rpt.ReportDay, rpa.PaymentMethod.Id, rpt.Type, rpt.CashRegisterId, case when rpt.Credited is null then 0 else 1 end");
            #endregion

            #region hSqlVat
            var hSqlVat = string.Format(@"
            select  rpt.ReportYear, rpt.ReportMonth, rpt.ReportDay, rpa.PaymentMethod.Id, rpt.Type, rpt.CashRegisterId,  
                    rva.Vat, sum(case when rpt.OrderTotalExcl + rpt.VatTotal = 0.0 then rva.Vat * (rva.Total + rva.ShippingCost + rva.PaymentCost)/(1 + rva.Vat) else (rva.Vat * (rva.Total + rva.ShippingCost + rva.PaymentCost) * rpa.Total) / ((1 + rva.Vat) * (rpt.OrderTotalExcl + rpt.VatTotal)) end), 
                    case when rpt.Credited is null then 0 else 1 end
            from {0} as rpt join rpt.OrderRptPays as rpa   
                join rpt.OrderRptVats as rva
            where rpt.ReportDate >= '{1:yyyy-MM-dd}'", typeof(OrderRpt).FullName, fromDate.Value);

            if (toDate != null)
                hSqlVat += string.Format(" and rpt.ReportDate < '{0:yyyy-MM-dd}' ", toDate.Value);

            if ((type ?? 0) != 0)
                hSqlVat += string.Format(" and rpt.Type = {0} ", type);

            hSqlVat += string.Format(@"
            group by rpt.ReportYear, rpt.ReportMonth, rpt.ReportDay, rpa.PaymentMethod.Id, rpt.Type, rpt.CashRegisterId, rva.Vat, case when rpt.Credited is null then 0 else 1 end ");
            #endregion

            #region hSqlZ
            var hSqlZ = string.Format(@"
            select  year(rpt.CreatedDate), month(rpt.CreatedDate), day(rpt.CreatedDate), rpt.CashRegisterNumber, 
                    rpt.TotalIncCash + rpt.TotalAddedCash, rpt.TotalTakeOutCash, rpt.ActualCashHoldingTotal, rpt.CashTransactionNumber, rpt.ReconInfo
            from {0} as rpt
            where rpt.CreatedDate >= '{1:yyyy-MM-dd}'", Type.GetType("Claw.Modules.Eshop.Cpos.Domain.Zreport,Claw.Modules.Eshop.Cpos").FullName, fromDate);

            if (toDate != null)
                hSqlZ += string.Format(" and rpt.CreatedDate < '{0:yyyy-MM-dd}' ", toDate.Value);

            if ((type ?? 0).InList(OrderType.Web))
                hSqlZ += " and rpt.Id = 0 ";

            #endregion

            var diPay = db.DataService.GetAll<PaymentMethod>().ToDictionary(m => m.Id, m => m);

            #region retTotal
            var diCard = GetList<object[]>(db, hSqlTotal3).Select(w => new { Order = (Domain.OrderRpt)w[0], Pay = (Domain.OrderRptPay)w[1] }).Select(w => new
            {
                Raw = w.Order,
                CardType = w.Order.CardType.TransformCard() ?? "Other", CardAmount = w.Pay.Total,
                Key = string.Format("{0}-{1}-{2}-{3}-{4}", w.Order.Type, w.Order.CashRegisterId, w.Order.ReportYear, w.Order.ReportMonth, w.Order.ReportDay)
            })
            .GroupBy(m => m.Key, (k2, lst2) => new { Key = k2, CardInfo = lst2.GroupBy(z => z.CardType).Select(z => new ZTreportModel.TerminalReconciliation { Name = z.Key, Count = z.Count(), Total = z.Sum(w => w.CardAmount) }).ToList() })
            .ToDictionary(w => w.Key, w => w.CardInfo);

            var diCardGcSale = GetList<object[]>(db, hSqlTotal3GcSale).Select(w => new { Order = (Domain.OrderRpt)w[0], Pay = (Domain.OrderRptPay)w[1] }).Select(w => new
            {
                Raw = w.Order,
                CardType = w.Pay.PaymentMethod.Id == 19 ? (w.Order.CardType.TransformCard() ?? "Other") : w.Pay.PaymentMethod.Name,
                CardAmount = w.Pay.GiftcardSales,
                Key = string.Format("{0}-{1}-{2}-{3}-{4}", w.Order.Type, w.Order.CashRegisterId, w.Order.ReportYear, w.Order.ReportMonth, w.Order.ReportDay)
            })
            .GroupBy(m => m.Key, (k2, lst2) => new { Key = k2, CardInfo = lst2.GroupBy(z => z.CardType).Select(z => new ZTreportModel.TerminalReconciliation { Name = z.Key, Count = z.Count(), Total = z.Sum(w => w.CardAmount) }).ToList() })
            .ToDictionary(w => w.Key, w => w.CardInfo);

            var diTotal = GetList<object[]>(db, hSqlTotal2)
                .Select(arr => new
                {
                    Year = arr[0].SafeChangeType<int>(),
                    Month = arr[1].SafeChangeType<int>(),
                    Day = arr[2].SafeChangeType<int>(),
                    Type = arr[3].SafeChangeType<byte>(),
                    RegisterId = arr[4].SafeChangeType<int?>(),
                    CreditCount = arr[5].SafeChangeType<int>(),
                })
                .Select(w => new { w.Type, w.RegisterId, w.Year, w.Month, w.Day, w.CreditCount, Key = string.Format("{0}-{1}-{2}-{3}-{4}", w.Type, w.RegisterId, w.Year, w.Month, w.Day) })
                .ToDictionary(w => w.Key, w => w);

            var retTotal = GetList<object[]>(db, hSqlTotal)
                .Select(arr => new
                {
                    Year = arr[0].SafeChangeType<int>(),
                    Month = arr[1].SafeChangeType<int>(),
                    Day = arr[2].SafeChangeType<int>(),
                    PaymentId = arr[3].SafeChangeType<int>(),
                    Type = arr[4].SafeChangeType<byte>(),
                    RegisterId = arr[5].SafeChangeType<int?>(),
                    TotalInc = arr[6].SafeChangeType<decimal>(),
                    TotalVat = arr[7].SafeChangeType<decimal>(),
                    Credited = arr[8].SafeChangeType<int>() != 0,
                    GiftcardSales = arr[9].SafeChangeType<decimal>(),
                    //CreditCount = arr[10].SafeChangeType<int>(),
                    GiftcardSalesReturn = arr[11].SafeChangeType<decimal>(),
                }).Select(w => 
                {
                    var key2 = string.Format("{0}-{1}-{2}-{3}-{4}", w.Type, w.RegisterId, w.Year, w.Month, w.Day);
                    return new
                    {
                        w.Type, w.RegisterId, w.Year, w.Month, w.Day, w.Credited, w.TotalInc, w.TotalVat, w.PaymentId, w.GiftcardSales, w.GiftcardSalesReturn,
                        Key = string.Format("{0}-{1}-{2}-{3}-{4}-{5}", w.Type, w.RegisterId, w.Year, w.Month, w.Day, w.PaymentId),
                        Key2 = key2,
                    };
                }).ToList();

            var retTotal2 = retTotal.GroupBy(m => m.Key, (k, l) =>
            {
                var tmp = l.ToList();
                var w = tmp[0];
                return new
                {
                    w.Type, w.RegisterId, w.Year, w.Month, w.Day, w.PaymentId, w.Key,
                    Payment = new ZTreportModel.PaymentModel()
                    {
                        Id = w.PaymentId, Name = diPay[w.PaymentId].GetName(),
                        TotalInc = tmp.Sum(z => z.TotalInc),
                        TotalExc = tmp.Sum(z => z.TotalInc - z.TotalVat)
                    },
                    Items = tmp,
                };
            }).ToList();

            #endregion

            #region retVat

            var retVat = GetList<object[]>(db, hSqlVat)
                .Select(arr => new
                {
                    Year = arr[0].SafeChangeType<int>(),
                    Month = arr[1].SafeChangeType<int>(),
                    Day = arr[2].SafeChangeType<int>(),
                    PaymentId = arr[3].SafeChangeType<int>(),
                    Type = arr[4].SafeChangeType<byte>(),
                    RegisterId = arr[5].SafeChangeType<int?>(),
                    Vat = arr[6].SafeChangeType<decimal>(),
                    TotalVat = arr[7].SafeChangeType<decimal>(),
                    Credited = arr[8].SafeChangeType<int>() != 0,
                }).Select(w => new
                {
                    w.Type, w.RegisterId, w.Year, w.Month, w.Day, w.PaymentId, w.Credited, w.Vat, w.TotalVat,
                    Key = string.Format("{0}-{1}-{2}-{3}-{4}-{5}", w.Type, w.RegisterId, w.Year, w.Month, w.Day, w.PaymentId),
                    Key2 = string.Format("{0}-{1}-{2}-{3}-{4}", w.Type, w.RegisterId, w.Year, w.Month, w.Day)
                }).ToList();

            var retVat2 = retVat.GroupBy(m => m.Key, (k, l) =>
            {
                var tmp = l.ToList();
                var w = tmp[0];
                return new
                {
                    w.Type, w.RegisterId, w.Year, w.Month, w.Day, w.PaymentId, w.Key,
                    Vats = tmp.Where(z => z.Vat != 0m).GroupBy(z => z.Vat, (k2, l2) => new { Value = k2, TotalVat = l2.Sum(z => z.TotalVat) }).ToList(),
                    Items = tmp,
                };
            }).ToList();

            #endregion

            #region retZ
            var retZ = GetList<object[]>(db, hSqlZ)
               .Select(arr => new
               {
                   Year = arr[0].SafeChangeType<int>(),
                   Month = arr[1].SafeChangeType<int>(),
                   Day = arr[2].SafeChangeType<int>(),
                   RegisterId = arr[3].SafeChangeType<int>(),
                   TotalIncCash = arr[4].SafeChangeType<decimal>(),
                   TotalTakeOutCash = arr[5].SafeChangeType<decimal>(),
                   ActualCashHoldingTotal = arr[6].SafeChangeType<decimal>(),
                   CashTransactionNumber = arr[7].SafeChangeType<int>(),
                   ReconInfo = arr[8].SafeChangeType<string>()
               }).Select(m => new 
               { 
                   m.Year, m.Month, m.Day, m.RegisterId, m.TotalIncCash, m.TotalTakeOutCash, m.ActualCashHoldingTotal, m.CashTransactionNumber, m.ReconInfo,
                   Key = $"{OrderType.Pos.Val()}-{m.RegisterId}-{m.Year}-{m.Month}-{m.Day}",
               })
               .GroupBy(m => m.Key, (k2, lst2) =>
               {
                   var tmp = lst2.ToList(); var m = tmp.Last();
                   return new { 
                       Key = k2, m.Year, m.Month, m.Day, m.RegisterId, 
                       TotalIncCash = tmp.Sum(z => z.TotalIncCash), 
                       TotalTakeOutCash = tmp.Sum(z => z.TotalTakeOutCash), 
                       m.ActualCashHoldingTotal, 
                       CashTransactionNumber = tmp.Sum(z => z.CashTransactionNumber),
                   };
               }).ToList();

            #endregion

            var lst = retTotal2.Join(retVat2, o => o.Key, i => i.Key, (o, i) => new { o, i, Key = $"{o.Type}-{o.RegisterId}-{i.PaymentId}-{o.Year}-{o.Month}-{o.Day}", Key2 = $"{o.Type}-{o.RegisterId}-{o.Year}-{o.Month}-{o.Day}" })
                .GroupBy(m => m.Key, (k, l) => new { Items = l.ToList(), Vats = l.SelectMany(z => z.i.Vats).ToList() })
                .Action(m => m.Items[0].o.Payment.Vats = m.Vats.GroupBy(z => z.Value, (k, l) => new ZTreportModel.VatModel() { Value = k, TotalVat = l.Sum(x => x.TotalVat) }).ToList()).Select(m => new { m.Items})
                .GroupBy(m => m.Items[0].Key2, (k, l) => new { Key2 = k, Items = l.SelectMany(z => z.Items).ToList(), Payments = l.Select(z => z.Items[0].o.Payment).ToList() })
                .Select(m => 
                {
                    var itmZ = retZ.FirstOrDefault(z => z.Key == m.Items[0].Key2);
                    return new ZTreportModel()
                    {
                        Type = m.Items[0].o.Type,
                        RegisterId = m.Items[0].o.RegisterId,
                        Date = new DateTime(m.Items[0].o.Year, m.Items[0].o.Month, m.Items[0].o.Day),
                        Payments = m.Payments,
                        CreditCount = diTotal.SafeGet(m.Key2).SafeProp(z => z.CreditCount),
                        CreditTotalInc = m.Items.Sum(z => z.o.Items.Sum(w => w.Credited ? w.TotalInc : 0)),
                        CreditTotalExc = m.Items.Sum(z => z.o.Items.Sum(w => w.Credited ? (w.TotalInc - w.TotalVat) : 0)),
                        CreditVats = m.Items.SelectMany(z => z.i.Items.Where(w => w.Credited).Select(w => new ZTreportModel.VatModel() { Value = w.Vat, TotalVat = w.TotalVat })).ToList(),
                        GiftCardSales = m.Items.Sum(z => z.o.Items.Sum(w => w.GiftcardSales)),
                        GiftCardSalesReturn = m.Items.Sum(z => z.o.Items.Sum(w => w.GiftcardSalesReturn)),
                        CashTransactionNumber = itmZ?.CashTransactionNumber ?? 0,
                        TotalIncCash = itmZ?.TotalIncCash,
                        TotalTakeOutCash = itmZ?.TotalTakeOutCash,
                        ActualCashHoldingTotal = itmZ?.ActualCashHoldingTotal,
                        TerminalRecons = diCard.SafeGet(m.Key2) ?? new List<ZTreportModel.TerminalReconciliation>(),
                        TerminalReconsGcSale = diCardGcSale.SafeGet(m.Key2) ?? new List<ZTreportModel.TerminalReconciliation>(),
                    };
                }).ToList();

            if(sumRow) lst.Add(new ZTreportModel()
            {
                Payments = new[]
                {
                    new ZTreportModel.PaymentModel()
                    {
                        TotalInc = lst.Sum(z => z.Payments.Sum(w => w.TotalInc)),
                        TotalExc = lst.Sum(z => z.Payments.Sum(w => w.TotalExc)),
                        Vats = lst.SelectMany(z => z.Payments.SelectMany(w => w.Vats)).GroupBy(m => m.Value, (k, l) => new ZTreportModel.VatModel()
                        { 
                            Value = k, TotalVat = l.Sum(z => z.TotalVat) 
                        }).ToList()
                    } 
                }.ToList()
            });

            return lst;
        }
        #endregion

        #region ReportGiftCard

        public static List<ReportGiftCardModel> ReportGiftCard(IDB db, DateTime? fromDate, DateTime? toDate, int pageIndex, int pageSize, out int totalRows)
        {
            totalRows = 0;
            if (fromDate == null) return new List<ReportGiftCardModel>();

            if (toDate != null) toDate = toDate.Value.AddDays(1);

            var args = new List<System.Tuple<string, string>>();
            var hSql = string.Format(@"
            select A.*, isnull(D.Id, C.Id) as OrderId, isnull(D.PaymentName, C.PaymentName) as OrderPaymentName, D.Credited
            from eshop.GiftCards as A left join eshop.OrderDetails as B on A.OrderDetailId = B.Id
                left join eshop.Orders as C on C.Id = B.OrderId
                left join eshop.Orders as D on (D.CreatedDate = C.CreatedDate or D.CreatedDate between DATEADD(second, -2, C.CreatedDate) and C.CreatedDate) and D.Id <> C.Id and D.OrderStatus = {0}
            where A.IssuedDate >= '{1:yyyy-MM-dd}' ", OrderStatus.Credit.Val(), fromDate.Value);

            if (toDate != null)
                hSql += string.Format(" and A.IssuedDate < '{0:yyyy-MM-dd}' ", toDate.Value);

            hSql += string.Format(" order by A.IssuedDate asc ");
            
            var ret = db.DataService.Session.CreateSQLQuery(hSql)
                .SetResultTransformer(NHibernate.Transform.Transformers.AliasToBean<ReportGiftCard>())
                .List<ReportGiftCard>();

            totalRows = ret.Count;

            var ret2 = (pageSize == int.MaxValue ? ret : ret.ToList().GetPage(pageIndex, pageSize)).Select(m => 
            { 
                var mod = Mapper.Map<ReportGiftCardModel>(m);
                return mod;
            }).ToList();

            return ret2;
        }

        #endregion
    }
}