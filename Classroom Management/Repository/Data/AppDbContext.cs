using Domain.Entity;
using System;
using System.Collections.Generic;
using System.Text;

namespace Repository.Data
{
    public class AppDbContext<T> where T : BaseEntity
    {
        public static List<T> datas = [];
    }
}
