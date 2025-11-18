
#nullable disable
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models;

[Table("FAIR")]
public class FairData
{
    public int FAIR_ID { get; set; } 

    public string FAIR_DESC { get; set; }

    public DateTime FAIR_START_DATE { get; set; }

    public DateTime FAIR_END_DATE { get; set; }

    public string? FAIR_STATEMENT_CODE { get; set; }

    public string? CUSTID { get; set; }
    public string? FAIR_HEAD_TYPE { get; set; }

    public string? FAIR_STATUS { get; set; }

    [ForeignKey("FAIR_HEAD_TYPE")]
    public Company company { get; set; }



}
[Table("MASTER_FAIR_HEAD")]
public class Company
{
    [Key]
    public string? FAIR_HEAD_ID { get; set; }
    public string? FAIR_HEAD_TYPE { get; set; }
}

[Table("FCM_MAS_STEP")]
public class MasStep
{
    [Key]
    public int? STEP_ID { get; set; }
    public string? STEP_NAME { get; set; }
}
[Table("FCM_TEMP_FILES")]
public class ImportFile
{
    [Key]  
    public int FILE_ID { get; set; }
    public string FILE_NAME { get; set; }
    public string? FILE_DESC { get; set; }
    public string BOOK_NO { get; set; }  
    public string FILE_STATUS { get; set; }
    public DateTime? CREATED_ON { get; set; }
    public string CREATED_BY { get; set; }
    public int? TOTAL_BILL { get; set; }
    public int? TOTAL_QTY { get; set; }
    public string? CUSTID { get; set; }
    public decimal? TOTAL_AMOUNT { get; set; }
    public decimal? TOTAL_AMT_EXCVAT { get; set; }
    public int? TOTAL_BILLTAX { get; set; }

    public int? TOTAL_QTY_BILLTAX { get; set; }

    public DateTime? BILL_DATE { get; set; }
    public decimal? SUM_AMT_BILLTAX { get; set; }
    public decimal? SUM_EXCAMT_BILLTAX { get; set; }
    public int? NUM_SHEET { get; set; }
    public string FILE_PATH { get; set; }
    
    public string? FAIR_HEAD_TYPE { get; set; }
    public string? FAIR_STATEMENT_CODE { get; set; }
    public string FLAG_DEL { get; set; }

 
    public int? FAIR_ID { get; set; }
    public int? STEP_ID { get; set; }


    [ForeignKey("STEP_ID")]
    public MasStep MasStep { get; set; }

 
    [ForeignKey("FAIR_ID")]
    public FairData Fair { get; set; }

   
}

[Table("FCM_TEMP_TOTAL_FILES")]
public class ImportTempTotalFile
{
   
    public string? BOOK_NO { get; set; }
    public string? BILL_NO { get; set; }
    public DateTime? BILL_DATE { get; set; } 
    public int? TOTAL_QTY { get; set; }
    public decimal? TOTAL_AMT_INCVAT { get; set; } 
    public decimal? TOTAL_NETAMT_INCVAT { get; set; } 
    public decimal? CUST_PAY_AMT { get; set; } 
    public string? CASHSHIRE_NAME { get; set; }
    public string? PAYMENT_TYPE { get; set; }
    public int? CREDITCARD_NO { get; set; } 
    public string? COMPANY { get; set; }
    public string? EMP_ID { get; set; }
    public string? BILL_TAX_ID { get; set; }
    public string? BILL_STATUS { get; set; }
    public string FILE_NAME { get; set; }
    public string FLAG_DEL { get; set; }
    public int FILE_ID { get; set; }

}

[Table("FCM_TEMP_ORDER_FILES")]
public class ImportTempOrderFile
{
    
    public string? BOOK_NO { get; set; }
    public string? BILL_NO { get; set; }
    public int? LINE_ITEM { get; set; } 
    public DateTime? BILL_DATE { get; set; }
    public int? TOTAL_QTY { get; set; }
    public string? ITEM_SKU { get; set; }
    public decimal? PRICE_BEF_DIS_INCVAT { get; set; }
    public decimal? NETPRICE_INCVAT { get; set; } 
    public decimal? AMOUNT_INVAT { get; set; } 
    public decimal? DISCOUNT { get; set; } 
    public decimal? NETAMOUNT_INCVAT { get; set; } 
    public string? EMP_ID { get; set; }
    public string? DOCUMENT { get; set; }
    public string? BILL_STATUS { get; set; }
    public string FLAG_DEL { get; set; }
    public string FILE_NAME { get; set; }

    public int FILE_ID { get; set; }

    
}




[Table("FCM_TEMP_TAX_FILES")]
    public class ImportTempTaxFile
    {
        
        public string? BOOK_NO { get; set; }
        public string? BILL_NO { get; set; }
        public DateTime? BILL_DATE { get; set; }
        public string? BILL_TAX_ID { get; set; }
         public string? CUSTOMER_ID_CARD { get; set; }
        public string? EMP_ID { get; set; }
        public decimal? TOTAL_NETAMT_INCVAT { get; set; } 
        public decimal? VAT_AMT { get; set; } 
        public decimal? TOTAL_NETAMT_EXCVAT { get; set; } 
        public int? TOTAL_QTY { get; set; } 
        public string? CUST_TEL { get; set; }
        public string FLAG_DEL { get; set; }
         public string? CUST_NAME { get; set; }
        public string? CUST_ADDR { get; set; }
        public string? CUST_POST { get; set; }
        public string FILE_NAME { get; set; }

        public int FILE_ID { get; set; }

       
}

[Table("FCM_FILES")]
public class UploadsFile
{
    [Key]
    public int FILE_ID { get; set; }
    public string FILE_NAME { get; set; }
    public string? FILE_DESC { get; set; }
    public string FILE_STATUS { get; set; }
    public DateTime? CREATED_ON { get; set; }
    public string CREATED_BY { get; set; }
    public string APPROVED_BY { get; set; }
    public int? NUM_SHEET { get; set; }
    public string FILE_PATH { get; set; }
    public decimal? TOTAL_AMT_EXCVAT { get; set; }
    public DateTime? BILL_DATE { get; set; }
    public DateTime? APPROVED_ON { get; set; }

    public string? APPROVED_RESULT { get; set; }

    public string? REJECTED_RESULT { get; set; }

    public string REJECTED_BY { get; set; }

    public DateTime? REJECTED_ON { get; set; }
    public int? TOTAL_QTY_BILLTAX { get; set; }
    public string? CUSTID { get; set; }
    public int? TOTAL_BILL { get; set; }
    public int? TOTAL_QTY { get; set; }
    public string BOOK_NO { get; set; }
    public decimal? TOTAL_AMOUNT { get; set; }

    public int? TOTAL_BILLTAX { get; set; }
    public decimal? SUM_AMT_BILLTAX { get; set; }
    public decimal? SUM_EXCAMT_BILLTAX { get; set; }
    public string? FAIR_STATEMENT_CODE { get; set; }
    public string? FAIR_HEAD_TYPE { get; set; }
    public string FLAG_DEL { get; set; }

    public int? FAIR_ID { get; set; }
    public int? STEP_ID { get; set; }
    [ForeignKey("STEP_ID")]
    public MasStep MasStep { get; set; }





}


[Table("FCM_ORDER_HEAD")]
public class ImportTotalFile
{
    [Key]
    public int ORD_HEAD_ID { get; set; }
    public string? BOOK_NO { get; set; }
    public string? BILL_NO { get; set; }
    public string FILE_NAME { get; set; }
    public DateTime? BILL_DATE { get; set; }
    public int? TOTAL_QTY { get; set; } 
    public decimal? TOTAL_AMT_INCVAT { get; set; } 
    public decimal? TOTAL_NETAMT_INCVAT { get; set; } 
    public decimal? CUST_PAY_AMT { get; set; } 
    public string? CASHSHIRE_NAME { get; set; }
    public string? PAYMENT_TYPE { get; set; }
    public int? CREDITCARD_NO { get; set; } 
    public string? COMPANY { get; set; }
    public string? EMP_ID { get; set; }
    public string? BILL_TAX_ID { get; set; }
    public string? BILL_STATUS { get; set; }

    public string? FLAG_DEL { get; set; }

    public int FILE_ID { get; set; }

    [ForeignKey("FILE_ID")]
    public UploadsFile UploadsFile { get; set; }
}

[Table("FCM_ORDER_DETAIL")]
public class ImportOrderFile
{
    [Key]
    public int ORD_DETAIL_ID { get; set; }
    public string? BOOK_NO { get; set; }
    public string? BILL_NO { get; set; }
    public string FILE_NAME { get; set; }
    public int LINE_ITEM { get; set; } 
    public DateTime? BILL_DATE { get; set; } 
    public int? TOTAL_QTY { get; set; } 
    public string? ITEM_SKU { get; set; }
    public decimal PRICE_BEF_DIS_INCVAT { get; set; } 
    public decimal NETPRICE_INCVAT { get; set; }
    public decimal? AMOUNT_INVAT { get; set; } 
    public decimal? DISCOUNT { get; set; } 
    public decimal? NETAMOUNT_INCVAT { get; set; } 
    public string? EMP_ID { get; set; }
    public string? DOCUMENT { get; set; }
    public string? BILL_STATUS { get; set; }
    public string? FLAG_DEL { get; set; }

    public int FILE_ID { get; set; }

    [ForeignKey("FILE_ID")]
    public UploadsFile UploadsFile { get; set; }
}




[Table("FCM_ORDER_TAX")]
public class ImportTaxFile
{
    [Key]
    public int ORD_TAX_ID { get; set; }
    public string? BOOK_NO { get; set; }
    public string? BILL_NO { get; set; }
    public DateTime? BILL_DATE { get; set; } 
    public string? BILL_TAX_ID { get; set; }
    public string? CUSTOMER_ID_CARD { get; set; }
    public string FILE_NAME { get; set; }
    public string? EMP_ID { get; set; }
    public decimal? TOTAL_NETAMT_INCVAT { get; set; } 
    public decimal? VAT_AMT { get; set; } 
    public decimal? TOTAL_NETAMT_EXCVAT { get; set; } 
    public int? TOTAL_QTY { get; set; } 
    public string? CUST_TEL { get; set; }
    public string? CUST_NAME { get; set; }
    public string? CUST_ADDR { get; set; }
    public string? CUST_POST { get; set; }
    public string? FLAG_DEL { get; set; }

    public int FILE_ID { get; set; }

    [ForeignKey("FILE_ID")]
    public UploadsFile UploadsFile { get; set; }

}

[Table("MASTER_USER_ROLE")]
public class UserRoles
{
    [Key]
    public int ID { get; set; }
    public string? EMP_ID { get; set; }
    public string? ROLE { get; set; }
    public bool? FLAG_DEL { get; set; }



 }

[Table("MASTER_ROLES")]
public class MasterRoles
{
    [Key]
    public int ROLE_ID { get; set; }
    public string ROLE_NAME { get; set; }
    public bool? FLAG_DEL { get; set; }


}


[Table("MASTER_USERNAME")]
public class UsersName
{
    [Key]
    public int ID { get; set; }
    public string? EMP_ID { get; set; }
    public string? EMP_NAME { get; set; }
    public string? EMP_SURNAME { get; set; }

    public string FLAG_DEL { get; set; }

}


[Table("FCM_MASTER_PAGE")]
public class MasterPage
{
    [Key]
    public int PAGE_ID { get; set; }
    public string? PAGE_NAME { get; set; }
    public bool? FLAG_DEL { get; set; }
    public int? ROLE_ID { get; set; }

    [ForeignKey("ROLE_ID")]
    public MasterRoles MasterRoles { get; set; }

}
[Table("FCM_LOGS")]
public class Logs
{
    [Key]
    public int LOG_ID { get; set; }
    public string? LOG_ACTION { get; set; }
    public string? LOG_DETAIL { get; set; }
    public DateTime? CREATED_ON { get; set; }
    public string? CREATED_BY { get; set; }


}
[Table("FCM_TEMP_ORDER_DETAIL_ITEM")]
public class ImportTempOrderItem
{
    [Key]
    public int ORDER_ITEM_ID { get; set; }
    public string BOOK_NO { get; set; }
    public string BILL_NO { get; set; }
    public int LINE_ITEM { get; set; }
    public int QTY { get; set; }
    public decimal PRICE_BEF_DIS_INCVAT { get; set; }
    public decimal PRICE_BEF_DIS_EXCVAT { get; set; }
    public decimal NET_PRICE_INCVAT { get; set; }
    public decimal NET_PRICE_EXCVAT { get; set; }
    public decimal VAT_AMT { get; set; }
    public decimal ADJUST_VAT { get; set; }
    public decimal NEW_ADJUST_VAT { get; set; }
    public decimal NEW_VAT_AMT { get; set; }
    public decimal NEW_NET_PRICE_EXCVAT { get; set; }
    public int? ORD_DETAIL_ID { get; set; }
    public string FLAG_DEL { get; set; }

    [ForeignKey("ORD_DETAIL_ID")]
    public ImportOrderFile ImportOrderFile { get; set; }

}
[Table("FCM_ORDER_DETAIL_ITEM")]
public class ImportOrderItem
{
    [Key]
    public int ORDER_ITEM_ID { get; set; }
    public string BOOK_NO { get; set; }
    public string BILL_NO { get; set; }
    public int LINE_ITEM { get; set; }
    public int QTY { get; set; }
    public decimal PRICE_BEF_DIS_INCVAT { get; set; }
    public decimal PRICE_BEF_DIS_EXCVAT { get; set; }
    public decimal NET_PRICE_INCVAT { get; set; }
    public decimal NET_PRICE_EXCVAT { get; set; }
    public decimal VAT_AMT { get; set; }
    public decimal ADJUST_VAT { get; set; }
    public decimal NEW_ADJUST_VAT { get; set; }
    public decimal NEW_VAT_AMT { get; set; }
    public decimal NEW_NET_PRICE_EXCVAT { get; set; }
    public int? ORD_DETAIL_ID { get; set; }
    public string FLAG_DEL { get; set; }

    [ForeignKey("ORD_DETAIL_ID")]
    public ImportOrderFile ImportOrderFile { get; set; }
}

[Table("FCM_SALES_CONSIGN_PRINT_HEADER")]
public class SalesConsignPrintHeader
{
    [Key]
    public string SALES_NO { get; set; }

    public string DELIVERY_NO { get; set; }
    public string SALES_ORG { get; set; }
    public string DISTR_CHAN { get; set; }
    public string DIVISION { get; set; }
    public string SOLD_TO { get; set; }
    public string PO_NUMBER { get; set; }
    public DateTime? DOC_DATE { get; set; }

    public float TOT_REQ_QTY { get; set; }
    public float TOT_DELIVERY_QTY { get; set; }
    public float TOT_NET_VALUE { get; set; }
    public float TOT_VAT_VALUE { get; set; }

    public string MMTYPE { get; set; }
    public float MOV_PR { get; set; }
    public DateTime? CREATE_ON { get; set; }
    public string CREATE_BY { get; set; }
    public string FAIR_STM_CODE { get; set; }
    public int FAIR_ID { get; set; }

    public float TOT_DLV_QTY { get; set; }
 
    public string FAIR_NAME { get; set; }
    public float TOT_ISSUE_QTY { get; set; }
    public float TOT_BAL_QTY { get; set; }

    public float TOT_PICKUP_QTY { get; set; }
}

[Table("FCM_SALES_CONSIGN_PRINT_ITEM")]
public class SalesConsignPrintItems
{
    [Key]
    public string SALES_NO { get; set; }
    
    [Key]
    public int SALES_ITEM { get; set; }

    [Key]
    public string DELIVERY_NO { get; set; }
    public string MATERIAL { get; set; }
    public float? REQ_QTY { get; set; }
    public float? NET_PRICE { get; set; }
    public float? NET_VALUE { get; set; }
    public float? VAT_VALUE { get; set; }
    public string MMTYPE { get; set; }
    public float? MOV_PR { get; set; }
    public string PLANT { get; set; }
    public string SHIP_POINT { get; set; }
    public string STGE_LOC { get; set; }
    public float? DLV_QTY { get; set; }
    public string SALES_UNIT { get; set; }
    public string BASE_UOM { get; set; }
    public string PROFIT_CTR { get; set; }
    public string ACCT_ASSGT { get; set; }
    public string CREATED_BY { get; set; }
    public string BUILDING { get; set; }
    public string FLOOR { get; set; }
    public float? RETAIL_PRICE { get; set; }
    public float? RETAIL_PRICE_INCVAT { get; set; }
    public float? NETPRICE_INCVAT { get; set; }
    public string MATERIAL_GROUP { get; set; }
    public float? STPRS { get; set; }
    public string PICK_LOC { get; set; }
    public float? ISSUE_QTY { get; set; }
    public float? PICKUP_QTY { get; set; }
    public float? BAL_QTY { get; set; }

    public string? PRD_BUS { get; set; }
    public string? PRD_BUS_DESC { get; set; }
         

}

[Table("SHEET_SALES_HEADER")]
public class Sheetsalesheader
{
    [Key]
    public string HEAD_ID { get; set; }
    public int FAIR_ID { get; set; }
 
   

}

[Table("SALES_CONSIGN_HEADER")]
public class SalesConsignHeader
{
    [Key]
    public string SALES_CONSIGN_NO { get; set; }


}

[Table("FCM_DOWNLOADTEXT_HEADER")]
public class DownloadSalesHeader
{
    [Key]
    public int HEAD_ID { get; set; }

    public string FAIR_ID { get; set; }
    public string SALES_NO { get; set; }
    public int TOT_QTY { get; set; }
    public decimal TOT_NET_PRICE_EXCVAT { get; set; }
    public string CREATED_BY { get; set; }
    public string FAIR_STATEMENT_CODE { get; set; }
    public string CUST_ID { get; set; }

    public DateTime CREATE_ON { get; set; }
    public decimal TOT_NET_PRICE_INCVAT { get; set; }
    public decimal TOT_VAT { get; set; }

    public string BOOK_NO { get; set; }


}

[Table("FCM_DOWNLOADTEXT_ITEM")]
public class DownloadSalesItem
{
    [Key]
    public int ITEM_ID { get; set; }

    public string BOOK_NO { get; set; }
    public string BILL_NO { get; set; }
    public int LINE_ITEM { get; set; }
    public  DateTime BILL_DATE { get; set; }
    public string PLANT { get; set; }

    public string STGE_LOC { get; set; }

    public string ITEM_SKU { get; set; }
    public float QTY { get; set; }
    public float NET_PRICE_EXCVAT { get; set; }

    public string SALES_NO { get; set; }

    public int HEAD_ID { get; set; }

    [ForeignKey("HAED_ID")]
    public DownloadSalesHeader DownloadSalesHeader { get; set; }

}

[Table("FCM_REPORT_BOOK_HEADER")]
public class ReportBookHeader
{
    [Key]
    public int REPORT_ID { get; set; }

    public string BOOK_NO { get; set; }
    public string BOOK_ID { get; set; }
    public int FAIR_ID { get; set; }
    public int BILL_START { get; set; }
    public int BILL_END { get; set; }
    public DateTime BOOK_DATE { get; set; }
    public decimal FREE_QUANTITY { get; set; }
    public decimal SALE_QUANTITY { get; set; }
    public decimal SALE_AMOUNT { get; set; }
    public decimal NET_QUANTITY { get; set; }
    public decimal NET_AMOUNT { get; set; }
    public decimal TOTAL_CASH { get; set; }

    public decimal TOTAL_CREDIT_CARD { get; set; }
    public decimal TOTAL_QRCODE { get; set; }
    public decimal TOTAL_COUPON { get; set; }

    public string CASHIER_NAME { get; set; }

    public decimal TOTAL_QTY { get; set; }
    public decimal TOTAL_AMOUNT { get; set; }

    public int TAX_TOTAL_BILL { get; set; }
    public decimal TAX_TOTAL_QTY { get; set; }
    public decimal TAX_TOTAL_AMOUNT { get; set; }

    public decimal TAX_TOTAL_VAT { get; set; }

    public string CREATED_BY { get; set; }
    public DateTime CREATED_ON { get; set; }
    public bool? FLAG_DEL { get; set; }

    public string PATH_FILE { get; set; }

    public int? CANCEL_BILL_COUNT { get; set; }

    public string? CANCEL_BILL_NO { get; set; }

    public decimal? CANCEL_TOTAL_QTY { get; set; }

    public decimal? CANCEL_TOTAL_AMOUNT { get; set; }
}