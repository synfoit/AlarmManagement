using System.Data;

namespace AlarmManagementAPI.Configuration
{
    public sealed class DbSession : IDisposable
    {
        private IDbConnection _db;
        public DbSession(IDbConnection db)
        {
            try
            {
                _db = db;
                _db.Open();

            }
            catch (Exception ex)
            {
                Dispose();
                throw ex;
            }

        }
        private bool IsDisposed { get; set; }
        public IDbConnection Connection => _db;

        ~DbSession()
        {
            Dispose();
        }

        public void Dispose()
        {
            if (IsDisposed)
                return;
            _db.Close();
            _db.Dispose();
            GC.SuppressFinalize(this);
            IsDisposed = true;
        }
    }
}