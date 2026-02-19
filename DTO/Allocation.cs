namespace FairControlManagement.DTO
{
    public class Allocation
    {
        public string ITEM_SKU { get; set; }
        public string SALES_NO { get; set; }
        public string PLANT { get; set; }
        public string STGE_LOC { get; set; }
        public int SALES_ITEM { get; set; }
        public float? QTY { get; set; }
        public float RemainQty { get; set; }
        public string SOLD_TO { get; set; }
        public int FAIR_ID { get; set; }
        public string FAIR_STM_CODE { get; set; }
        public string SALES_DATE { get; set; }

    }
}
