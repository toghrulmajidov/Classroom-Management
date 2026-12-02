using Domain.Entity;
using Repository.Data;
using Repository.Repos.Interface;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Repository.Repos
{
    public class BaseRepository<T> : IBaseRepository<T> where T : BaseEntity
    {
        public void Create(T entity)
        {
            if (entity is null)
            {
                throw new ArgumentNullException(nameof(entity));
            }

            AppDbContext<T>.datas.Add(entity);
        }

        public void Delete(T entity)
        {
            if (entity is null)
            {
                throw new ArgumentNullException(nameof(entity));
            }

            AppDbContext<T>.datas.Remove(entity);
        }

        public List<T> GetAll()
        {
            return AppDbContext<T>.datas;
        }

        public List<T> SearchCondition(Func<T, bool> func)
        {
            if (func is null)
            {
                throw new ArgumentNullException(nameof(func));
            }

            return AppDbContext<T>.datas.Where(func).ToList();
        }

        public void Update(T entity)
        {
            if (entity is null)
            {
                throw new ArgumentNullException(nameof(entity));
            }

            int index = AppDbContext<T>.datas.FindIndex(x => x != null && x.Id == entity.Id);
            if (index != -1)
            {
                AppDbContext<T>.datas[index] = entity;
            }
        }

        public T GetById(int id)
        {
            return AppDbContext<T>.datas.FirstOrDefault(x => x != null && x.Id == id);
        }

        public void DeleteAll()
        {
            AppDbContext<T>.datas.Clear();
        }
    }
}