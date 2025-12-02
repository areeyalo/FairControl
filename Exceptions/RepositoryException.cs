namespace FairControlManagement.Exceptions
{
    public class RepositoryException : Exception
    {
        public RepositoryException(string messsage, Exception? innerException = null)
            : base(messsage, innerException) { }
    }
}
