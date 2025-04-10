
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

    [ForeignKey("FAIR_HEAD_TYPE")]
    public Company? company { get; set; }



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
    public int? NUM_SHEET { get; set; }
    public string? SHEET_LIST { get; set; }
    public string FILE_PATH { get; set; }
    
    public string? FAIR_HEAD_TYPE { get; set; }
    public string? FAIR_STATEMENT_CODE { get; set; }
    public string FLAG_DEL { get; set; }

 
    public int? FAIR_ID { get; set; }
    public int? STEP_ID { get; set; }


    [ForeignKey("STEP_ID")]
    public MasStep? MasStep { get; set; }

 
    [ForeignKey("FAIR_ID")]
    public FairData? Fair { get; set; }

   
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
    [Key]
    public string? BOOK_NO { get; set; }
    public string? BILL_NO { get; set; }
    public int? LINE_ITEM { get; set; } 
    public DateTime? BILL_DATE { get; set; }
    public int? TOTAL_QTY { get; set; }
    public string? ITEM_SKU { get; set; }
    public decimal? NETPRICE_EXCVAT { get; set; }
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
        [Key]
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
    public int? NUM_SHEET { get; set; }
    public string? SHEET_LIST { get; set; }
    public string FILE_PATH { get; set; }
    public decimal? TOTAL_AMT_EXCVAT { get; set; }
    public DateTime? BILL_DATE { get; set; }
    public int? TOTAL_QTY_BILLTAX { get; set; }
    public string? CUSTID { get; set; }
    public int? TOTAL_BILL { get; set; }
    public int? TOTAL_QTY { get; set; }
    public string BOOK_NO { get; set; }
    public decimal? TOTAL_AMOUNT { get; set; }

    public int? TOTAL_BILLTAX { get; set; }
    public decimal? SUM_AMT_BILLTAX { get; set; }

    public string? FAIR_STATEMENT_CODE { get; set; }
    public string? FAIR_HEAD_TYPE { get; set; }
    public string FLAG_DEL { get; set; }

    public int? FAIR_ID { get; set; }
    public int? STEP_ID { get; set; }

   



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
    public UploadsFile? UploadsFile { get; set; }
}

[Table("FCM_ORDER_DETAIL")]
public class ImportOrderFile
{
    [Key]
    public int ORD_HEAD_ID { get; set; }
    public string? BOOK_NO { get; set; }
    public string? BILL_NO { get; set; }
    public string FILE_NAME { get; set; }
    public int? LINE_ITEM { get; set; } 
    public DateTime? BILL_DATE { get; set; } 
    public int? TOTAL_QTY { get; set; } 
    public string? ITEM_SKU { get; set; }
    public decimal? NETPRICE_EXCVAT { get; set; } 
    public decimal? NETPRICE_INCVAT { get; set; }
    public decimal? AMOUNT_INVAT { get; set; } 
    public decimal? DISCOUNT { get; set; } 
    public decimal? NETAMOUNT_INCVAT { get; set; } 
    public string? EMP_ID { get; set; }
    public string? DOCUMENT { get; set; }
    public string? BILL_STATUS { get; set; }
    public string? FLAG_DEL { get; set; }

    public int FILE_ID { get; set; }

    [ForeignKey("FILE_ID")]
    public UploadsFile? UploadsFile { get; set; }
}




[Table("FCM_ORDER_TAX")]
public class ImportTaxFile
{
    [Key]
    public int ORD_HEAD_ID { get; set; }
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
    public UploadsFile? UploadsFile { get; set; }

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


