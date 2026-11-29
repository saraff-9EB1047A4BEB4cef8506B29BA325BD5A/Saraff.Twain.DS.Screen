using System;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using FormsScreen = System.Windows.Forms.Screen;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Saraff.Twain.DS.Screen.IntegrationTests.Twain;

namespace Saraff.Twain.DS.Screen.IntegrationTests {

    [TestClass]
    [TestCategory("TWAIN-2.4")]
    [TestCategory("Installed")]
    [TestCategory("TWAIN-2.4-UI")]
    public sealed class DsmUserInterfaceTests {

        [TestMethod]
        public void Dsm_ShowUiDisplaysAndClosesSourceUi() {
            if(Environment.GetEnvironmentVariable("SARAFF_SCREEN_DS_UI_TESTS") != "1") {
                Assert.Inconclusive("Set SARAFF_SCREEN_DS_UI_TESTS=1 to run the interactive Source UI test.");
            }
            TestEnvironment.RequireInstalledDirectory();
            if(FormsScreen.PrimaryScreen == null) {
                Assert.Inconclusive("No interactive desktop is available.");
            }

            TwainRunner.Run(session => {
                session.AssertSuccess(session.Enable(showUi: true), 0, "MSG_ENABLEDS");

                var _window = WaitForSourceWindow("Saraff Screen DS", TimeSpan.FromSeconds(15));
                Assert.AreNotEqual(IntPtr.Zero, _window, "The Data Source did not display its user interface.");

                NativeWindowFinder.PostClose(_window);
                var _closed = WaitUntilClosed(_window, TimeSpan.FromSeconds(15));
                Assert.IsTrue(_closed, "The Data Source user interface did not close.");

                var _disable = session.Disable();
                if(_disable != TwRc.Success) {
                    Assert.AreEqual(TwRc.Failure, _disable);
                    Assert.AreEqual(TwCc.SeqError, session.GetCondition(),
                        "MSG_DISABLEDS after MSG_CLOSEDSREQ must either succeed or report TWCC_SEQERROR.");
                    session.CloseDataSource();
                }
            });
        }

        private static IntPtr WaitForSourceWindow(string title, TimeSpan timeout) {
            var _deadline = DateTime.UtcNow + timeout;
            while(DateTime.UtcNow < _deadline) {
                Application.DoEvents();

                var _window = NativeWindowFinder.FindByTitle(title);
                if(_window != IntPtr.Zero) {
                    var _class = GetClassName(_window);
                    if(_class.StartsWith("WindowsForms10.Window", StringComparison.OrdinalIgnoreCase)) {
                        return _window;
                    }
                    if(_class == "#32770") {
                        NativeWindowFinder.PostClose(_window);
                        Assert.Fail("The Data Source displayed a modal error dialog instead of its acquisition UI.");
                    }
                }

                Thread.Sleep(50);
            }
            return IntPtr.Zero;
        }

        private static bool WaitUntilClosed(IntPtr window, TimeSpan timeout) {
            var _deadline = DateTime.UtcNow + timeout;
            while(DateTime.UtcNow < _deadline) {
                Application.DoEvents();
                if(!NativeWindowFinder.IsWindow(window)) {
                    return true;
                }
                Thread.Sleep(50);
            }
            return false;
        }

        private static string GetClassName(IntPtr window) {
            var _buffer = new StringBuilder(256);
            GetClassName(window, _buffer, _buffer.Capacity);
            return _buffer.ToString();
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "GetClassNameW", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        private static extern int GetClassName(IntPtr handle, StringBuilder className, int maxCount);
    }
}


