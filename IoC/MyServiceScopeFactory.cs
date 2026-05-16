using IoC.Interface;

namespace IoC
{
    internal class MyServiceScopeFactory : IServiceScopeFactory
    {
        private readonly MyContainer _root;

        public MyServiceScopeFactory(MyContainer root)
        {
            _root = root;
        }

        public IServiceScope CreateScope()
        {
            return new Scope(_root);
        }
    }
}