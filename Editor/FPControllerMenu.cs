using UnityEditor;
using Caraher.FPController;
using UnityEngine;

namespace Caraher.FPControlller.Editor
{
    public class FPControllerMenu
    {
        [MenuItem("Tools/FPController/Log Hello")]
        public static void LogHelloMenu()
        {
            HelloPackage.LogHello();
        }

            
            
    }
}

