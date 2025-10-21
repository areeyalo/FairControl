using Azure;
using FairControlManagement.Controllers;
using FairControlManagement.DTO;
using FairControlManagement.Models;
using DevFairPrintUpdate;
using System.Data;
using System.Globalization;
using System.Net;
using System.ServiceModel;

namespace FairControlManagement.Services
{
    public class LoadDataServices
    {
        private readonly string _connectionString;

        public LoadDataServices(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }
      
        public FairPrintResponse GetDataFairPrint(string sap_url, string username, string password, List<string> salesConsignNos,List<SaleConsign> listSaleConsign, ref string errorMsg)
        {
            try
            {
                var binding = new BasicHttpBinding
                {
                    MaxBufferSize = 104857600,
                    MaxReceivedMessageSize = 104857600,
                    ReaderQuotas = new System.Xml.XmlDictionaryReaderQuotas
                    {
                        MaxDepth = 64,
                        MaxStringContentLength = 104857600,
                        MaxArrayLength = 104857600,
                        MaxBytesPerRead = 4096,
                        MaxNameTableCharCount = 16384
                    },
                    Security = new BasicHttpSecurity
                    {
                        Mode = BasicHttpSecurityMode.TransportCredentialOnly,
                        Transport = { ClientCredentialType = HttpClientCredentialType.Basic }
                    },

                  
                    OpenTimeout = TimeSpan.FromMinutes(5),
                    CloseTimeout = TimeSpan.FromMinutes(5),
                    SendTimeout = TimeSpan.FromMinutes(5),
                    ReceiveTimeout = TimeSpan.FromMinutes(5)
                };


                var endpoint = new EndpointAddress(sap_url);
                var client = new Z_WS_TWC_SD_FAIR_PRINTClient(binding, endpoint);

                client.ClientCredentials.UserName.UserName = username;
                client.ClientCredentials.UserName.Password = password;
                client.ClientCredentials.ServiceCertificate.Authentication.CertificateValidationMode =
                    System.ServiceModel.Security.X509CertificateValidationMode.PeerOrChainTrust;

                
                var request = new Z_BAPI_TWC_SD_FAIR_PRINTRequest
                {
                    DOC_TYPE = "Z1K2",
                    SALES_ORG = "1000",
                    DISTR_CHAN = "20",
                    DIVISION = "00"
                
                };
                request.ORDER_HEADERS_OUT = Array.Empty<ZBAPI_FAIR_HEAD02>();
                request.ORDER_ITEMS_OUT = Array.Empty<ZBAPI_FAIR_ITEM02>();
                request.ISALESDATESELECTION = Array.Empty<ZBAPI_SALESDATE>();
                request.SOLD_TO = Array.Empty<ZBAPI_CUSTOMER>();
                request.RETURN = Array.Empty<BAPIRET2>();
                request.PICK_DATE = new ZBAPI_SALESDATE();


                #region SALES_CONSIGN 
                var SC_DOC_SELECTION = new ZBAPI_SALESNO[salesConsignNos.Count];
                for (int i = 0; i < salesConsignNos.Count; i++)
                {
                    SC_DOC_SELECTION[i] = new ZBAPI_SALESNO
                    {
                        SIGN = "I",
                        OPTION = "EQ",
                        VBELN_LOW = salesConsignNos[i],
                        VBELN_HIGH = ""
                    };
                }

                //int k = 1;
                //for (int i = 0; i < k; i++)
                //{
                //    SC_DOC_SELECTION[i] = new ZBAPI_SALESNO
                //    {
                //        SIGN = "I",
                //        OPTION = "EQ",
                //        VBELN_LOW = salesConsignNos[i],
                //        VBELN_HIGH = ""
                //    };
                //}
                request.ISALESDOCSELECTION = SC_DOC_SELECTION;
                #endregion

                #region SOLD_TO
                ZBAPI_CUSTOMER[] ZBAPI_CUSTOMER = new ZBAPI_CUSTOMER[listSaleConsign.Count];
                int j = 0;
                foreach (SaleConsign consign in listSaleConsign)
                {
                    ZBAPI_CUSTOMER customer = new ZBAPI_CUSTOMER();
                    customer.SIGN = "I";
                    customer.OPTION = "EQ";
                    customer.KUNNR_LOW = consign.SOLD_TO;

                    ZBAPI_CUSTOMER[j] = customer;
                    j++;

                }
                //ZBAPI_CUSTOMER[] ZBAPI_CUSTOMER = new ZBAPI_CUSTOMER[1];

                //var consign = listSaleConsign.FirstOrDefault();
                //if (consign != null)
                //{
                //    ZBAPI_CUSTOMER[0] = new ZBAPI_CUSTOMER
                //    {
                //        SIGN = "I",
                //        OPTION = "EQ",
                //        KUNNR_LOW = consign.SOLD_TO
                //    };
                //}

                request.SOLD_TO = ZBAPI_CUSTOMER;
                #endregion

                #region SALES_DATE
                var saleDates = new ZBAPI_SALESDATE[1];

                //var saledate = new ZBAPI_SALESDATE();
                //saledate.DATE_LOW = listSaleConsign[0].FAIR_START_DATE?.ToString("yyyy-MM-dd");
                //saledate.DATE_HIGH = DateTime.Now.ToString("yyyy-MM-dd");
                //saledate.SIGN = "I";
                //saledate.OPTION = "BT";
                //saleDates[0] = saledate;
                //request.ISALESDATESELECTION = saleDates;

                ZBAPI_SALESDATE[] ZBAPI_SALESDATE = new ZBAPI_SALESDATE[1];
                ZBAPI_SALESDATE saledate = new ZBAPI_SALESDATE();
                saledate.DATE_LOW = listSaleConsign[0].SALES_DATE;
                saledate.DATE_HIGH = listSaleConsign[listSaleConsign.Count - 1].SALES_DATE;
                saledate.SIGN = "I";
                saledate.OPTION = "BT";

                ZBAPI_SALESDATE[0] = saledate;
                request.ISALESDATESELECTION = ZBAPI_SALESDATE;
                #endregion

                var response = client.Z_BAPI_TWC_SD_FAIR_PRINTAsync(request).Result;

                return new FairPrintResponse
                {
                    OrderHeaders = response.ORDER_HEADERS_OUT,
                    OrderItems = response.ORDER_ITEMS_OUT
                };
            }
            catch (Exception ex)
            {
                errorMsg = ex.ToString(); 
                return null;
            }
        }

    }
}
