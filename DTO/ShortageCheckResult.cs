using FairControlManagement.Models;

namespace FairControlManagement.DTO
{
    public class ShortageCheckResult
    {

        public bool HasError { get; set; }
        public string ErrorType { get; set; }
        public Dictionary<string, List<float>> ErrorWithSale { get; set; }

        public Dictionary<string, float> ErrorNoSaleOrder { get; set; }

        public List<OrderDetailDTO> OrderDetails { get; set; }
        public List<dynamic> UpdatedOrderDetails { get; set; }

        public string ErrorTableHtml { get; set; }
        public string ErrorMessage { get; set; }

        public List<GeneratedFile> GeneratedFilePathsTemp { get; set; }
        public List<GeneratedFile> GeneratedFilePathsTax { get; set; }
        public List<GeneratedFile> SummaryFilePaths { get; set; }

        public decimal TotalQtyAll { get; set; }
        public decimal TotalNetPriceExcvatAll { get; set; }
        public decimal TotalNetPriceIncvatAll { get; set; }
        public decimal TotalVatAll { get; set; }



    }
}
