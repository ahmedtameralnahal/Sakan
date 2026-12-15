using Microsoft.EntityFrameworkCore.Storage;
using Sakan.DAL.DataBase;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.DAL.Repositories.Implementaion
{
    internal class TransactionManager : ITransactionManager
    {
        private readonly ApplicationDbContext _db;

        public TransactionManager(ApplicationDbContext db)
        {
            _db = db;
        }

        public IDbTransactionHandle Begin()
        {
            var current = _db.Database.CurrentTransaction;
            return current is not null
                ? new DbTransactionHandle(current, ownsTransaction: false)
                : new DbTransactionHandle(_db.Database.BeginTransaction(), ownsTransaction: true);
        }
    }

    internal sealed class DbTransactionHandle : IDbTransactionHandle
    {
        private readonly IDbContextTransaction _transaction;
        private readonly bool _ownsTransaction;
        private bool _completed;

        public DbTransactionHandle(IDbContextTransaction transaction, bool ownsTransaction)
        {
            _transaction = transaction;
            _ownsTransaction = ownsTransaction;
        }

        public void Commit()
        {
            if (_completed)
                throw new InvalidOperationException("The transaction has already been completed.");

            if (_ownsTransaction)
                _transaction.Commit();
            _completed = true;
        }

        public void Rollback()
        {
            if (_completed)
                return;

            if (_ownsTransaction)
                _transaction.Rollback();
            _completed = true;
        }

        public void Dispose()
        {
            if (!_completed)
            {
                try
                {
                    if (_ownsTransaction)
                        _transaction.Rollback();
                }
                finally
                {
                    _completed = true;
                }
            }

            if (_ownsTransaction)
                _transaction.Dispose();
        }
    }
}
