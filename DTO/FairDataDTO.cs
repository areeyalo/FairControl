using DocumentFormat.OpenXml.Drawing;
using DocumentFormat.OpenXml.Presentation;
using FairControlManagement.Models;

namespace FairControlManagement.DTO
{
    public class FairDataDTO
    {

        public int FILE_ID { get; set; }
        public int FAIR_ID { get; set; }
        public DateTime? FAIR_START_DATE { get; set; }
        public DateTime? FAIR_END_DATE { get; set; }
        public string FILE_NAME { get; set; }
        public string FILE_STATUS { get; set; }
        public DateTime? CREATED_ON { get; set; }
        public DateTime? BILL_DATE { get; set; }
        public DateTime? APPROVED_ON { get; set; }
        public string? BILL_STATUS { get; set; }
        public string CREATED_BY { get; set; }
        public string FILE_PATH { get; set; }
        public string APPROVED_BY { get; set; }
        public string FAIR_DESC { get; set; } 
        public string BOOK_ID { get; set; }
        public string BILL_START { get; set; }
        public string BILL_END { get; set; }
        public decimal? SUM_AMOUNT { get; set; }
        public string CUST_NAME { get; set; }
        public int TOTAL_BILLTAX { get; set; }
        public decimal? SUM_AMT_BILLTAX { get; set; }
        public decimal? SUM_EXCAMT_BILLTAX { get; set; }
        public string BOOK_NO { get; set; }
        public decimal? TOTAL_AMOUNT { get; set; }
        public int? STEP_ID { get; set; }
        public string FAIR_HEAD_TYPE { get; set; }
        public string FAIR_STATEMENT_CODE { get; set; }
        public string FAIR_CODE { get; set; }
        public string FAIR_NAME { get; set; }
        public string CUST_ID { get; set; }

        public string BILL_NO { get; set; }
        public int? TOTAL_QTY { get; set; }
        public decimal? TOTAL_AMOUNT_BEFORE_VAT { get; set; }
        public string? CASHSHIRE_NAME { get; set; }
        public string? PAYMENT_TYPE { get; set; }
        public string? FLAG_DEL { get; set; }
        public int? CREDITCARD_NO { get; set; }
        public int? BILL_NO_EXCVAT { get; set; }
        public int? QTY_EXCVAT { get;set;}
        public int? TOTAL_BILL { get; set; }
        public int? TOTAL_BILLNOTTAX { get; set; }
        public int? TOTAL_QTY_BILLTAX { get; set; }
        public string? EMP_ID { get; set; }
        public string? CUSTID { get; set; }
        public string? CUSTNO { get; set; }
        public string? CUSTOMER_ID_CARD { get; set; }

        public decimal? VAT_AMT { get; set; }

        public string? CUST_TEL { get; set; }

        public string? CUST_ADDR { get; set; }

        public string? CUST_POST { get; set; }

        public decimal? TOTAL_AMT_EXCVAT { get; set; }
        public decimal? TOTAL_AMT_INCVAT { get; set; }
        public decimal? TOTAL_NETAMT_EXCVAT { get; set; }
       
        public string? BILL_TAX_ID { get; set; }
        public decimal? TOTAL_NETAMT_INCVAT { get; set; }
        public string BOOK_NO_STEP10 { get; set; }  
        public string BOOK_NO_STEP20 { get; set; }
        public int DOWNLOADCOUNT { get; set; }
        public string DOWNLOADTIME { get; set; }
        public string VALIDATION_MESSAGE { get; set; }
        
        public int? SUM_QTY { get; set; }

        public decimal? SUM_NEW_VAT_AMT { get; set; }

        public decimal? SUM_NEW_NET_PRICE_EXCVAT { get; set; }
        public decimal? SUM_NETPRICE_INCVAT { get; set; }
        public decimal? NET_QUANTITY { get; set; }

        public int? NEW_TOTAL_BILL { get; set; }

        public decimal? NET_AMOUNT { get; set; }

        public decimal? TOTAL_QTY_REPORT { get; set; }
        public decimal?  TOTAL_AMOUNT_REPORT { get; set; }

        public int? TAX_TOTAL_BILL_REPORT { get; set; }

        public decimal? TAX_TOTAL_QTY_REPORT { get; set; }

        public decimal? TAX_TOTAL_AMOUNT_INCVAT_REPORT { get; set; }

        public decimal? TAX_TOTAL_AMOUNT_EXCVAT_REPORT { get; set; }

        public decimal? TAX_TOTAL_VAT_REPORT { get; set; }

        public int? TOTAL_BILLNO_REPORT { get; set; }

        public bool IS_INCORRECT { get; set; }

        public bool DIFF_BILL_TAX_ID { get; set; }
        public bool DIFF_TOTAL_QTY_BILLTAX { get; set; }
        public bool DIFF_SUM_AMT_BILLTAX { get; set; }
        public bool DIFF_TOTAL_BILL { get; set; }
        public bool DIFF_TOTAL_QTY { get; set; }
        public bool DIFF_TOTAL_AMOUNT { get; set; }
        
        public bool DIFF_SUM_AMT_EXCVAT_BILLTAX { get; set; } 

        public string REJECTED_BY { get; set; }

        public DateTime? REJECTED_ON { get; set; }

        public string REJECTED_RESULT { get; set; }

        public int? TOTALFILEID { get; set; }
        public int? ORDERFILEID { get; set; }
        public int? TAXFILEID { get; set; }

        public List<DownloadLog> DOWNLOAD_LOGS { get; set; } = new List<DownloadLog>();
        public List<ImportTempTotalFile> ImportTempTotalFile { get; set; }
        public List<ImportTempOrderFile> ImportTempOrderFile { get; set; }
        public List<ImportTempTaxFile> ImportTempTaxFile { get; set; }
       
    }
}
