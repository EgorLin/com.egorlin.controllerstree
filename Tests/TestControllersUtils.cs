using System;

namespace App.Scripts.Modules.ControllersTree.Tests
{
    public static class TestControllersUtils
    {
        public static string GenerateTestGuid()
        {
            return Guid.NewGuid()
                       .ToString();
        }
    }
}