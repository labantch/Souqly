using System;
using System.Collections.Generic;
using System.Text;

namespace Souqly.Business.Interfaces.Repositories
{
    public interface IGenericRepository<T,TKey>
        where T : class
        where TKey : notnull
    {
        Task<IEnumerable<T>> GetAllAsync();

        Task<T?> GetByIdAsync(TKey id);
        void Add(T entity);
        void Update(T entity);
        void Delete(T entity);
        Task SaveAsync();
    }
}
