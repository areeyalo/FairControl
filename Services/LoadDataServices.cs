using Azure;
using QAS_FAIR_PRINT;
using System.Data;
using System.Globalization;
using System.Net;
using System.ServiceModel;

namespace FairControlManagement.Services
{
    public class LoadDataServices
    {
        public string GetDataFairPrint(string sap_url, string username, string password, DataTable dtSalesConsignNo, ref string errorMsg)
        {
            try
            {
                //binding
                BasicHttpBinding binding = new BasicHttpBinding();
                //If you need HTTP with Basic Auth for internal network or dev environments. Otherwise remove these two lines:
                binding.Security.Mode = BasicHttpSecurityMode.TransportCredentialOnly;
                binding.Security.Transport.ClientCredentialType = HttpClientCredentialType.Basic;

                //authenciate
                EndpointAddress endpoint = new EndpointAddress(sap_url);
                Z_WS_TWC_SD_FAIR_PRINTClient client = new Z_WS_TWC_SD_FAIR_PRINTClient(binding, endpoint);
                //client.Endpoint.Address = new EndpointAddress(url);
                client.ClientCredentials.UserName.UserName = username;
                client.ClientCredentials.UserName.Password = password;
                //trust certivate
                client.ClientCredentials.ServiceCertificate.Authentication.CertificateValidationMode = System.ServiceModel.Security.X509CertificateValidationMode.PeerOrChainTrust;



                #region Assign Fixed Value
                string DOC_TYPE = "Z1K2";
                string SALES_ORG = "1000";
                string DISTR_CHAN = "20";
                string DIVISION = "00";

                Z_BAPI_TWC_SD_FAIR_PRINTRequest request = new Z_BAPI_TWC_SD_FAIR_PRINTRequest();
                request.DOC_TYPE = DOC_TYPE;
                request.SALES_ORG = SALES_ORG;
                request.DIVISION = DIVISION;
                request.DISTR_CHAN = DISTR_CHAN;
                #endregion


                #region Assign Sales Consign No
                ZBAPI_SALESNO[] SC_DOC_SELECTION = new ZBAPI_SALESNO[1];
                int salesIndex = 0;
                //foreach (DataRow dr in dtSalesConsignNo.Rows)
                //{
                //    String salesConsignNo = dr["SALES_CONSIGN_NO"].ToString().Trim();

                //    ZBAPI_SALESNO salesDoc = new ZBAPI_SALESNO();
                //    salesDoc.SIGN = "I";
                //    salesDoc.OPTION = "EQ";
                //    salesDoc.VBELN_LOW = salesConsignNo;
                //    salesDoc.VBELN_HIGH = "";
                //    SC_DOC_SELECTION[salesIndex] = salesDoc;


                //    salesIndex++;
                //}

                ZBAPI_SALESNO salesDoc = new ZBAPI_SALESNO();
                salesDoc.SIGN = "I";
                salesDoc.OPTION = "EQ";
                salesDoc.VBELN_LOW = "1720019787";
                salesDoc.VBELN_HIGH = "";
                SC_DOC_SELECTION[salesIndex] = salesDoc;

                ZBAPI_SALESDATE[] salesDate = new ZBAPI_SALESDATE[0];
                ZBAPI_FAIR_HEAD02[] headerout = new ZBAPI_FAIR_HEAD02[0];
                ZBAPI_FAIR_ITEM02[] itemsout = new ZBAPI_FAIR_ITEM02[0];
                BAPIRET2[] _return = new BAPIRET2[0];
                ZBAPI_CUSTOMER[] SOLD_TO = new ZBAPI_CUSTOMER[0];

                request.ISALESDOCSELECTION = SC_DOC_SELECTION;
                request.ISALESDATESELECTION = salesDate;
                request.ORDER_HEADERS_OUT = headerout;
                request.ORDER_ITEMS_OUT = itemsout;
                request.SOLD_TO = SOLD_TO;
                request.RETURN = _return;
                #endregion

                #region Start Call Webservice

                Task<Z_BAPI_TWC_SD_FAIR_PRINTResponse> response = client.Z_BAPI_TWC_SD_FAIR_PRINTAsync(request);
                Z_BAPI_TWC_SD_FAIR_PRINTResponse result = response.Result;

                #endregion

                //after get result > do something
                //foreach (ZBAPI_FAIR_HEAD02 header in result.ORDER_HEADERS_OUT)
                // {
                //     string po_number = header.PO_NUMBER.ToString().Trim();
                //     string dist = header.DISTR_CHAN.ToString();
                // }
                return "OK";
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message;
                return null;
            }
        }
        //public void UpdateSAPSalesConsign(String salesConsignNoWhereIn)
        //{
        //    CultureInfo us = new CultureInfo("en-US");
        //    UserProfileSessionModels userProfile = new UserProfileSessionModels();
        //    if (userProfile.empId == null)
        //    {
        //        Response.Redirect("Login.aspx");
        //    }

        //    ConSAP conSap = new ConSAP();
        //    SapProfileModels sapProfile = conSap.printSalesConsign();
        //    Z_WS_TWC_SD_FAIR_PRINTService salesService = new Z_WS_TWC_SD_FAIR_PRINTService();
        //    salesService.Url = sapProfile.url;
        //    try
        //    {

        //        SalesConsignPrintEntities salesPrintEntities = new SalesConsignPrintEntities();


        //        string sapid = sapProfile.username; string sappwd = sapProfile.password;
        //        NetworkCredential credentials = new NetworkCredential(sapid, sappwd);
        //        salesService.Credentials = credentials;

        //        string DOC_TYPE = "Z1K2";
        //        string SALES_ORG = "1000";
        //        string DISTR_CHAN = "20";
        //        string DIVISION = "00";

        //        BAPIRET2[] RETURN = new BAPIRET2[0];
        //        ZBAPI_SALESDATE[] SC_DATE_SELECTION = new ZBAPI_SALESDATE[0];
        //        //ZBAPI_SALESNO[] SC_DOC_SELECTION = new ZBAPI_SALESNO[0];
        //        ZBAPI_FAIR_HEAD01[] SC_HEAD_OUT = new ZBAPI_FAIR_HEAD01[0];
        //        ZBAPI_FAIR_ITEM01[] SC_ITEM_OUT = new ZBAPI_FAIR_ITEM01[0];
        //        ZBAPI_CUSTOMER[] CUSTOMER_SELECTION = new ZBAPI_CUSTOMER[0];



        //        string Errmsg = "";

        //        DataTable dtSalesConsignNo = salesPrintEntities.findSalesConsignForWsPrint(ref Errmsg, salesConsignNoWhereIn);
        //        ZBAPI_SALESNO[] SC_DOC_SELECTION = new ZBAPI_SALESNO[dtSalesConsignNo.Rows.Count];
        //        int salesIndex = 0;
        //        foreach (DataRow dr in dtSalesConsignNo.Rows)
        //        {
        //            String salesConsignNo = dr["SALES_CONSIGN_NO"].ToString().Trim();

        //            ZBAPI_SALESNO salesDoc = new ZBAPI_SALESNO();
        //            salesDoc.SIGN = "I";
        //            salesDoc.OPTION = "EQ";
        //            salesDoc.VBELN_LOW = salesConsignNo;
        //            salesDoc.VBELN_HIGH = "";
        //            SC_DOC_SELECTION[salesIndex] = salesDoc;


        //            salesIndex++;
        //        }

        //        //ZBAPI_SALESNO[] SC_DOC_SELECTION = new ZBAPI_SALESNO[0];
        //        //ZBAPI_SALESNO salesDoc = new ZBAPI_SALESNO();
        //        //salesDoc.SIGN = "I";
        //        //salesDoc.OPTION = "BT";
        //        //salesDoc.VBELN_LOW = "1420030002";
        //        //salesDoc.VBELN_HIGH = "1420030009";
        //        //SC_DOC_SELECTION[0] = salesDoc;

        //        //ZBAPI_SALESDATE[] SC_DATE_SELECTION = new ZBAPI_SALESDATE[1];
        //        //ZBAPI_SALESDATE salesDate = new ZBAPI_SALESDATE();
        //        //salesDate.SIGN = "I";
        //        //salesDate.OPTION = "BT";
        //        //salesDate.DATE_LOW = "2021-12-01";
        //        //salesDate.DATE_HIGH = "2021-12-31";
        //        //SC_DATE_SELECTION[0] = salesDate;


        //        //ZBAPI_CUSTOMER[] CUSTOMER_SELECTION = new ZBAPI_CUSTOMER[0];
        //        //ZBAPI_CUSTOMER cust_in = new ZBAPI_CUSTOMER();
        //        //cust_in.SIGN = "I";
        //        //cust_in.OPTION = "EQ";
        //        //cust_in.KUNNR_LOW = "";
        //        //cust_in.KUNNR_HIGH = "";
        //        //CUSTOMER_SELECTION[0] = cust_in;

        //        salesService.Z_BAPI_TWC_SD_FAIR_PRINT(DISTR_CHAN, DIVISION, DOC_TYPE
        //            , ref SC_DATE_SELECTION, ref SC_DOC_SELECTION, ref SC_HEAD_OUT
        //            , ref SC_ITEM_OUT, ref RETURN, SALES_ORG, ref CUSTOMER_SELECTION);

        //        String rtnMsg = "";
        //        foreach (BAPIRET2 rtn in RETURN)
        //        {
        //            rtnMsg += "<div style='margin-top: -2px; font-size:14px;'>";
        //            rtnMsg += "<hr>";
        //            rtnMsg += "<b>Message V0 : </b>" + rtn.MESSAGE + "<br/>";
        //            rtnMsg += "<b>Message V1 : </b>" + rtn.MESSAGE_V1 + "<br/>";
        //            rtnMsg += rtn.MESSAGE_V2 != "" ? "<b>Message V2 : </b>" + rtn.MESSAGE_V2 + "<br/>" : "";
        //            rtnMsg += rtn.MESSAGE_V3 != "" ? "<b>Message V3 : </b>" + rtn.MESSAGE_V3 + "<br/>" : "";
        //            rtnMsg += rtn.MESSAGE_V4 != "" ? "<b>Message V4 : </b>" + rtn.MESSAGE_V4 + "<br/>" : "";
        //            rtnMsg += "</div>";
        //        }

        //        List<SalesConsignPrintHeaderModels> salesHeadModelsList = new List<SalesConsignPrintHeaderModels>();
        //        String headMsg = "";
        //        foreach (ZBAPI_FAIR_HEAD01 head in SC_HEAD_OUT)
        //        {
        //            SalesConsignPrintHeaderModels salesHeadModel = new SalesConsignPrintHeaderModels();
        //            salesHeadModel.salesNo = head.SALES_NO;
        //            salesHeadModel.deliveryNo = head.DELIVERY_NO;
        //            salesHeadModel.salesOrg = head.SALES_ORG;
        //            salesHeadModel.distrChan = head.DISTR_CHAN;
        //            salesHeadModel.division = head.DIVISION;
        //            salesHeadModel.soldTo = head.SOLD_TO;
        //            salesHeadModel.poNumber = head.PO_NUMBER;
        //            salesHeadModel.docDate = Convert.ToDateTime(head.DOC_DATE, us); // 2021-03-19
        //            salesHeadModel.totReqQty = (double)head.TOT_REQ_QTY;

        //            salesHeadModel.totNetValue = (double)head.TOT_NET_VALUE;
        //            salesHeadModel.totVatValue = (double)head.TOT_VAT_VALUE;
        //            salesHeadModel.mmType = head.MMTYPE;
        //            salesHeadModel.movPr = (double)head.MOV_PR;
        //            salesHeadModel.createBy = userProfile.empId;
        //            salesHeadModel.totDeliveryQty = head.TOT_DLV_QTY;

        //            headMsg += "<div style='margin-top: -2px; font-size:14px;'>";
        //            headMsg += "<hr>";
        //            headMsg += "<b>Head Sales Order : </b>" + salesHeadModel.salesNo + "<br/>";
        //            headMsg += "<b>Head Sales Order Date : </b>" + salesHeadModel.docDate.ToString("dd/MM/yyyy", us) + "<br/>";
        //            headMsg += "</div>";


        //            salesHeadModelsList.Add(salesHeadModel);
        //        }

        //        List<SalesConsignPrintItemModels> salesItemModelsList = new List<SalesConsignPrintItemModels>();
        //        String itemMsg = "";
        //        foreach (ZBAPI_FAIR_ITEM01 item in SC_ITEM_OUT)
        //        {
        //            SalesConsignPrintItemModels salesItemModel = new SalesConsignPrintItemModels();
        //            salesItemModel.salesNo = item.SALES_NO;
        //            salesItemModel.salesItem = int.Parse(item.SALES_ITEM);
        //            salesItemModel.deliveryNo = item.DELIVERY_NO;
        //            salesItemModel.material = item.MATERIAL;
        //            salesItemModel.reqQty = (double)item.REQ_QTY;
        //            salesItemModel.netPrice = (double)item.NET_PRICE;
        //            salesItemModel.netValue = (double)item.NET_VALUE;
        //            salesItemModel.vatValue = (double)item.VAT_VALUE;
        //            salesItemModel.mmType = item.MMTYPE; // 2021-03-19
        //            salesItemModel.movPr = (double)item.MOV_PR;
        //            salesItemModel.plant = item.PLANT;
        //            salesItemModel.shipPoint = item.SHIP_POINT;
        //            salesItemModel.valType = item.VAL_TYPE;
        //            salesItemModel.stgeLoc = item.STGE_LOC;
        //            salesItemModel.dlvQty = (double)item.DLV_QTY;
        //            salesItemModel.salesUnit = item.SALES_UNIT;
        //            salesItemModel.baseUom = item.BASE_UOM;
        //            salesItemModel.profitCtr = item.PROFIT_CTR;
        //            salesItemModel.acctAssgt = item.ACCT_ASSGT;
        //            salesItemModel.createDate = Convert.ToDateTime(item.CREATE_DATE, us); // 2021-03-19
        //            salesItemModel.recTime = item.REC_TIME;
        //            salesItemModel.createdBy = item.CREATED_BY;
        //            salesItemModel.pickStorage = item.PICK_LOC;
        //            salesItemModel.building = item.BUILDING;
        //            salesItemModel.floor = item.FLOOR;
        //            salesItemModel.retPrice = (double)item.RETAIL_PRICE;
        //            salesItemModel.retPriceIncVat = (double)item.RETAIL_PRICE_INCVAT;
        //            salesItemModel.netPriceIncVat = (double)item.NETPRICE_INCVAT;
        //            salesItemModel.standPriceIncVat = (double)item.STPRS;
        //            salesItemModel.matGroup = item.MATKL;

        //            itemMsg += "<div style='margin-top: -2px; font-size:14px;'>";
        //            itemMsg += "<hr>";
        //            itemMsg += "<b>Item Sales Order : </b>" + salesItemModel.salesNo + "<br/>";
        //            itemMsg += "<b>Item Sales Item : </b>" + salesItemModel.salesItem + "<br/>";
        //            itemMsg += "</div>";


        //            salesItemModelsList.Add(salesItemModel);
        //        }

        //        // Clear & Insert Sales Document SAP
        //        salesPrintEntities.deleteSalesConsignPrint(ref Errmsg, salesHeadModelsList);
        //        salesPrintEntities.insertSalesConsignPrintHeader(ref Errmsg, salesHeadModelsList);
        //        salesPrintEntities.insertSalesConsignPrintItem(ref Errmsg, salesItemModelsList);

        //    }

        //    catch (Exception err)
        //    {
        //        //msgTitle.Text = "Error Message Alert!";
        //        lbMsg.Text = "Error : " + err.ToString() + "<br/>";
        //    }
        //}


    }
}
