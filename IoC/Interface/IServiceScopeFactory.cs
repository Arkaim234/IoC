using System;
using System.Collections.Generic;
using System.Text;

namespace IoC.Interface
{
    public interface IServiceScopeFactory
    {
        IServiceScope CreateScope();
    }
}
