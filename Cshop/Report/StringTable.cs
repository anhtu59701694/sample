using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using Claw.Modules.Eshop.Models;

namespace Claw.Modules.Eshop { internal class StringTable : Report.StringTable { } }
  
namespace Claw.Modules.Eshop.Report
{
    public class StringTable : Order.StringTable
    {
        public static string GetBoolTempl(string field)
        {
            return string.Format("<div style='position: relative;'><div style='display:none;height: 13px; background: url(&quot;/areas/admin/styles/images/icon_btn.png&quot;) no-repeat scroll -5px -180px / 20px auto; position: absolute; width: 10px; left: 11px; top: -1px;'></div><a href='javascript:void(0);' class='#:({0}?\"enable\":\"disable\")#' /></div>", field);
        }

        public static string ErrMsgFromDateNotGreaterToDate
        {
            get { return "From Date must not be greater than To Date".ModLocalize(); }
        }

        public static string ManageReports
        {
            get { return "Manage reports".ModLocalize("Manage reports"); }
        }

        public static string ReportSalesByMonth
        {
            get { return "Report sales by month".ModLocalize("Report sales by month"); }
        }

        public static string ReportSalesByMonthDetail
        {
            get { return "Report sales by month detail".ModLocalize(); }
        }

        public static string ReportOrderType
        {
            get { return "Report Order Type".ModLocalize(", Type:"); }
        }

        public static string ReportRecurOrder
        {
            get { return "Report recurring order".ModLocalize(); }
        }

        public static string ReportMonths
        {
            get { return "Report months".ModLocalize("Months"); }
        }

        public static string ReportSupplier
        {
            get { return "Report Supplier".ModLocalize("Totalrapport"); }
        }

        public static string ReportManufacturer
        {
            get { return "Report Manufacturer".ModLocalize("Totalrapport"); }
        }

        public static string ReportProductSales
        {
            get { return "Report product sales".ModLocalize("Report product sales"); }
        }

        public static string ReportSalesMatch
        {
            get { return "Report salesmatch".ModLocalize("Report salesmatch"); }
        }

        public static string ReportProductSalesDetail
        {
            get { return "Report product sales detail".ModLocalize(); }
        }


        public static string ReportCustSales
        {
            get { return "Report customer sales".ModLocalize(); }
        }

        public static string ReportInvoice
        {
            get { return "Report invoice".ModLocalize(); }
        }

        public static string ReportZ
        {
            get { return "Z-Report".ModLocalize(); }
        }
        public static string ReportZt
        {
            get { return "ZT-report".ModLocalize(); }
        }

        public static string ReportGiftCard
        {
            get { return "Report gift card".ModLocalize(); }
        }

        public static string ViewZReport
        {
            get { return "View z-report".ModLocalize(); }
        }

        public static string ReportInventory
        {
            get { return "Report inventory".ModLocalize(); }
        }

        public static string ReportPayment
        {
            get { return "Report payment".ModLocalize(); }
        }

        public static string RptTotal
        {
            get { return "Report_Total".ModLocalize("Totalt"); }
        }

        public static string ReportInvoiceTitle
        {
            get { return "Report_Invoice_Title".ModLocalize("Faktura Rapport {0} - {1}"); }
        }

        public static string ExportPdf
        {
            get { return "Export to pdf".ModLocalize(); }
        }

        public static string ExportInvoiceAccounting2Pdf
        {
            get { return "Invoices to accounting (pdf)".ModLocalize(); }
        }

        public static string ExportInvoiceAccounting2Excel
        {
            get { return "Invoices to accounting (excel)".ModLocalize(); }
        }

        public static string RptVat
        {
            get { return "Rpt Vat".ModLocalize("mva"); }
        }

        public static string RptVatTotalExc
        {
            get { return "Rpt total excl mva percent".ModLocalize("Totalt (eks. mva) {0}%"); }
        }

        public static string RptWeb
        {
            get { return "Rpt web".ModLocalize("Web"); }
        }

        public static string RptCpos
        {
            get { return "Rpt cpos".ModLocalize("Cpos All"); }
        }

        public static string RptCashRegister
        {
            get { return "Rpt cash register".ModLocalize("Cpos {0}"); }
        }

        public static string RptBrowse
        {
            get { return "Browse category".ModLocalize("Browse"); }
        }

        public static string SelectCurrency
        {
            get { return "Select currency".ModLocalize(); }
        }

        public static string SelectValue
        {
            get { return "Select value".ModLocalize(); }
        }

        public static string Variant
        {
            get { return "Variant".ModLocalize(); }
        }

        public static string ReportGeneratedDate
        {
            get { return "Report Generated Date".ModLocalize("Rapporten ble generert"); }
        }

        public static string DBYearText
        {
            get { return "DBYearText".ModLocalize("Year"); }
        }

        public static string DBStatisticChartTitleMonth
        {
            get { return "DBStatisticChartTitleMonth".ModLocalize("Daily sales statistics of the last 2 months"); }
        }

        public static string DBStatisticChartTitle
        {
            get { return "DBStatisticChartTitle".ModLocalize("Monthly sales statistics of the last 2 years"); }
        }

        public static string SearchNameOrEmail
        {
            get { return "Search Name or email".ModLocalize("Name or email"); }
        }
        public static string ExportZTReport2Excel
        {
            get { return "Export ztreport to excel".ModLocalize("Export ZT-report"); }
        }
        public static string SelectSupplier
        {
            get { return "Select supplier".ModLocalize(); }
        }
    }   
}