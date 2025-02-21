using FairControlManagement.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using static FairControlManagement.Models.ImportTempOrderFile;

namespace FairControlManagement.DTO
{
    public class UploadFairData
    {
        public int FAIR_ID { get; set; }
        public string FAIR_DESC { get; set; }

        public DateTime? FAIR_START_DATE { get; set; }

        public DateTime? FAIR_END_DATE { get; set; }

        public List<FairDataDTO> FairData { get; set; }
       
        public List<IFormFile> files { get; set; }
      
        public Responsemessage responsemessage { get; set; }

        public List<ImportTempTotalFile> ImportTempTotalFile { get; set; }
        public List<ImportTempOrderFile> ImportTempOrderFile { get; set; }
        public List<ImportTempTaxFile> ImportTempTaxFile { get; set; }
        public List<SelectListItem> selectFairItems { get; set; }

        public int SelectFairId { get; set; }

    }
}
