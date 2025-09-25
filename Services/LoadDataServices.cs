using Azure;
using FairControlManagement.Controllers;
using FairControlManagement.DTO;
using FairControlManagement.Models;
using DevFairPrint;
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
        //public string GetDataFairPrint(string sap_url, string username, string password, DataTable dtSalesConsignNo, ref string errorMsg)
        //{
        //    try
        //    {
        //        //binding
        //        BasicHttpBinding binding = new BasicHttpBinding();
        //        //If you need HTTP with Basic Auth for internal network or dev environments. Otherwise remove these two lines:
        //        binding.Security.Mode = BasicHttpSecurityMode.TransportCredentialOnly;
        //        binding.Security.Transport.ClientCredentialType = HttpClientCredentialType.Basic;

        //        //authenciate
        //        EndpointAddress endpoint = new EndpointAddress(sap_url);
        //        Z_WS_TWC_SD_FAIR_PRINTClient client = new Z_WS_TWC_SD_FAIR_PRINTClient(binding, endpoint);
        //        //client.Endpoint.Address = new EndpointAddress(url);
        //        client.ClientCredentials.UserName.UserName = username;
        //        client.ClientCredentials.UserName.Password = password;
        //        //trust certivate
        //        client.ClientCredentials.ServiceCertificate.Authentication.CertificateValidationMode = System.ServiceModel.Security.X509CertificateValidationMode.PeerOrChainTrust;



        //        #region Assign Fixed Value
        //        string DOC_TYPE = "Z1K2";
        //        string SALES_ORG = "1000";
        //        string DISTR_CHAN = "20";
        //        string DIVISION = "00";

        //        Z_BAPI_TWC_SD_FAIR_PRINTRequest request = new Z_BAPI_TWC_SD_FAIR_PRINTRequest();
        //        request.DOC_TYPE = DOC_TYPE;
        //        request.SALES_ORG = SALES_ORG;
        //        request.DIVISION = DIVISION;
        //        request.DISTR_CHAN = DISTR_CHAN;
        //        #endregion


        //        #region Assign Sales Consign No
        //        ZBAPI_SALESNO[] SC_DOC_SELECTION = new ZBAPI_SALESNO[1];
        //        int salesIndex = 0;
        //        //foreach (DataRow dr in dtSalesConsignNo.Rows)
        //        //{
        //        //    String salesConsignNo = dr["SALES_CONSIGN_NO"].ToString().Trim();

        //        //    ZBAPI_SALESNO salesDoc = new ZBAPI_SALESNO();
        //        //    salesDoc.SIGN = "I";
        //        //    salesDoc.OPTION = "EQ";
        //        //    salesDoc.VBELN_LOW = salesConsignNo;
        //        //    salesDoc.VBELN_HIGH = "";
        //        //    SC_DOC_SELECTION[salesIndex] = salesDoc;


        //        //    salesIndex++;
        //        //}

        //        ZBAPI_SALESNO salesDoc = new ZBAPI_SALESNO();
        //        salesDoc.SIGN = "I";
        //        salesDoc.OPTION = "EQ";
        //        salesDoc.VBELN_LOW = "1720019787";
        //        salesDoc.VBELN_HIGH = "";
        //        SC_DOC_SELECTION[salesIndex] = salesDoc;

        //        ZBAPI_SALESDATE[] salesDate = new ZBAPI_SALESDATE[0];
        //        ZBAPI_FAIR_HEAD02[] headerout = new ZBAPI_FAIR_HEAD02[0];
        //        ZBAPI_FAIR_ITEM02[] itemsout = new ZBAPI_FAIR_ITEM02[0];
        //        BAPIRET2[] _return = new BAPIRET2[0];
        //        ZBAPI_CUSTOMER[] SOLD_TO = new ZBAPI_CUSTOMER[0];

        //        request.ISALESDOCSELECTION = SC_DOC_SELECTION;
        //        request.ISALESDATESELECTION = salesDate;
        //        request.ORDER_HEADERS_OUT = headerout;
        //        request.ORDER_ITEMS_OUT = itemsout;
        //        request.SOLD_TO = SOLD_TO;
        //        request.RETURN = _return;
        //        #endregion

        //        #region Start Call Webservice

        //        Task<Z_BAPI_TWC_SD_FAIR_PRINTResponse> response = client.Z_BAPI_TWC_SD_FAIR_PRINTAsync(request);
        //        Z_BAPI_TWC_SD_FAIR_PRINTResponse result = response.Result;

        //        #endregion

        //        //after get result > do something
        //        //foreach (ZBAPI_FAIR_HEAD02 header in result.ORDER_HEADERS_OUT)
        //        // {
        //        //     string po_number = header.PO_NUMBER.ToString().Trim();
        //        //     string dist = header.DISTR_CHAN.ToString();
        //        // }
        //        return "OK";
        //    }
        //    catch (Exception ex)
        //    {
        //        errorMsg = ex.Message;
        //        return null;
        //    }
        //}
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
                request.ISALESDOCSELECTION = SC_DOC_SELECTION;

                request.ORDER_HEADERS_OUT = Array.Empty<ZBAPI_FAIR_HEAD02>();
                request.ORDER_ITEMS_OUT = Array.Empty<ZBAPI_FAIR_ITEM02>();
                request.ISALESDATESELECTION = Array.Empty<ZBAPI_SALESDATE>();
                request.SOLD_TO = Array.Empty<ZBAPI_CUSTOMER>();
                request.RETURN = Array.Empty<BAPIRET2>();
                request.PICK_DATE = new ZBAPI_SALESDATE();
                

                #region SOLD_TO
                ZBAPI_CUSTOMER[] ZBAPI_CUSTOMER = new ZBAPI_CUSTOMER[listSaleConsign.Count];
                int j = 0;
                foreach(SaleConsign consign in listSaleConsign)
                {
                    ZBAPI_CUSTOMER customer = new ZBAPI_CUSTOMER();
                    customer.SIGN = "I";
                    customer.OPTION = "EQ";
                    customer.KUNNR_LOW = consign.SOLD_TO;

                    ZBAPI_CUSTOMER[j] = customer;
                    j++;
                }

                request.SOLD_TO = ZBAPI_CUSTOMER;

                #endregion

                #region

                ZBAPI_SALESDATE[] ZBAPI_SALESDATE = new ZBAPI_SALESDATE[1];
    
                
                ZBAPI_SALESDATE saledate = new ZBAPI_SALESDATE();
                saledate.DATE_LOW = listSaleConsign[0].SALES_DATE;
                saledate.DATE_HIGH = listSaleConsign[listSaleConsign.Count-1].SALES_DATE;
                saledate.SIGN = "I";
                saledate.OPTION = "BT";
            
                ZBAPI_SALESDATE[0] = saledate;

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
