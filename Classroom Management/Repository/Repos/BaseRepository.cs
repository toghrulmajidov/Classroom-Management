using Domain.Entity;
using Repository.Data;
using Repository.Repos.Interface;
using System;
using System.Collections.Generic;
using System.Text;

namespace Repository.Repos
{
    public class BaseRepository<T> : IBaseRepository<T> where T : BaseEntity
    {
        public void Create(T entity)
        {
            AppDbContext<T>.datas.Add(entity);
        }

        public void Delete(T entity)
        {
            AppDbContext<T>.datas.Remove(entity);
        }

        public List<T> GetAll()
        {
            return AppDbContext<T>.datas;
        }

        public List<T> SearchCondition(Func<T, bool> func)
        {
            return AppDbContext<T>.datas.Where(func).ToList();
        }

        public void Update(T entity)
        {
            AppDbContext<T>.datas[entity.Id] = entity;
        }

        public T GetById(int id)
        {
            return AppDbContext<T>.datas[id];
        }
    }
}
