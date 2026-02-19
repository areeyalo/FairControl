using System.ComponentModel.DataAnnotations;
using FairControlManagement.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using static FairControlManagement.Models.ImportTempOrderFile;

namespace FairControlManagement.DTO
{
    public class UploadFairData
    {
        public int FILE_ID { get; set; }
        public int FAIR_ID { get; set; }
        public string FAIR_DESC { get; set; }
        public string BOOK_NO { get; set; }

        [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}", ApplyFormatInEditMode = true)]
        [DataType(DataType.Date)]
        public DateTime? FAIR_START_DATE { get; set; }

        public DateTime? FAIR_END_DATE { get; set; }
        public string FAIR_STATEMENT_CODE { get; set; }
        public string? FLAG_DEL { get; set; }
        public string FILE_STATUS { get; set; }
        public int? STEP_ID { get; set; }
        public List<FairDataDTO> FairData { get; set; }
        public string FileName { get; set; }
        public string CurrentFileType { get; set; }

        public int TOTAL_BILL { get; set; }
       public int TOTAL_QTY { get; set; }
        public decimal TOTAL_AMOUNT { get; set; }
        public int TOTAL_BILLTAX { get; set; }
        public List<IFormFile> files { get; set; }
        public Responsemessage responsemessage { get; set; }
        public string FAIR_HEAD_TYPE { get; set; }
        public List<ImportTempTotalFile> ImportTempTotalFile { get; set; } = new List<ImportTempTotalFile>(); 
        public List<ImportTempOrderFile> ImportTempOrderFile { get; set; } = new List<ImportTempOrderFile>();
        public List<ImportTempTaxFile> ImportTempTaxFile { get; set; } = new List<ImportTempTaxFile>();
        public List<ImportTotalFile> ImportTotalFile { get; set; }
        public List<ImportOrderFile> ImportOrderFile { get; set; }

        public List<ImportTaxFile> ImportTaxFile { get; set; }

        public List<SelectListItem> selectFairItems { get; set; }
     
        public List<SelectListItem> fairDataList { get; set; }
        public List<SelectListItem> SelectBillDateItems { get; set; }

        public string BILL_DATE { get; set; }

        public int? SelectFairId { get; set; }

        public List<int> SelectFairIds { get; set; } = new List<int>();
        public string? SelectFairStatementCode { get; set; }
        public bool IS_INCORRECT { get; set; }

        public string? selectedCustId { get; set; }
        public int SelectCompanyId { get; set; }
        public int TotalBook { get; set; }
        public int TotalBookImport { get; set; }
        public int TotalBookApproved { get; set; }
        public int TotalBookRejected { get; set; }
        public bool SelectedBillDate { get; set; }
        public bool SelectedFairDate { get; set; }

        public decimal TotalBill { get; set; }
        public decimal TotalQty { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal TotalBillTax { get; set; }

        public int TempFilesCountBefore { get; set; }
        public int TempFilesCountAfter { get; set; }
        public int TempTotalFilesCountBefore { get; set; }
        public int TempTotalFilesCountAfter { get; set; }
        public int TempOrderFilesCountBefore { get; set; }
        public int TempOrderFilesCountAfter { get; set; }
        public int TempTaxFilesCountBefore { get; set; }
        public int TempTaxFilesCountAfter { get; set; }

        public string SaveSuccessMessage { get; set; }

        public int TotalSUM_QTY { get; set; }
        public int TotalNEW_TOTAL_BILL { get; set; }
        public decimal TotalSUM_NEW_VAT_AMT { get; set; }
        public decimal TotalSUM_NEW_NET_PRICE_EXCVAT { get; set; }
        public decimal TotalSUM_NETPRICE_INCVAT { get; set; }

    }

}
