namespace FairControlManagement.Models
{
    public class DefaultContext
    {
        public string username { get; set; }
        public string password { get; set; }
        public string empID { get; set; }
    }
    public class DefaultConfigData
    {
        public static string webUrl = "https://twcapi.wacoal.co.th/AuthenTwc/login/user";
        // ex. https://twcapi.wacoal.co.th/AuthenTwc/user/get?username=99999
        public static string webGetUrl = "https://twcapi.wacoal.co.th/AuthenTwc/user/get";
        public static string webLdapUrl = "https://twcapi.wacoal.co.th/AuthenTwc/user/LDAP";
        public static string webAdUrl = "https://twcapi.wacoal.co.th/AuthenTwc/user/AD";
    }
}
