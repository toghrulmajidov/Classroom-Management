using Domain.Entity;
using System;
using System.Collections.Generic;
using System.Text;

namespace Repository.Repos.Interface
{
    public interface IBaseRepository<T> where T : BaseEntity
    {
        void Create (T entity);
        void Delete(T entity);
        void Update(T entity);
        List<T> GetAll();
        List<T> SearchCondition(Func<T, bool> func);
        T GetById(int id);
        void DeleteAll();
    }
}
