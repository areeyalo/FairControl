using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace faircontrolmanagement.DTO
{
    public class ReportBookBodyDTO
    {
        [JsonPropertyName("filePath")]
        public string? FilePath { get; set; }

        [JsonPropertyName("createdBy")]
        public string? CreatedBy { get; set; }
    }
}