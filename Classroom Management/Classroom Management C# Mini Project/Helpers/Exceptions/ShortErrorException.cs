using System;
using System.Collections.Generic;
using System.Text;

namespace Classroom_Management_C__Mini_Project.Helpers.Exceptions
{
    public class ShortErrorException : Exception
    {
        public ShortErrorException(string message) : base(message)
        {
        }
    }
}
