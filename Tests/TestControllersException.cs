using System;

namespace App.Scripts.Modules.ControllersTree.Tests
{
    public class TestControllersException : Exception
    {
        public readonly string ThrowerCallerName;

        public TestControllersException(string throwerCallerName)
        {
            ThrowerCallerName = throwerCallerName;
        }
    }
}
