using System;
using System.Threading;
using NorasJalopyMods.App;

namespace NorasJalopyMods.Windows.Tests
{
    public sealed class SingleInstanceTests
    {
        readonly string name = "NorasJalopyMods-test-" + Guid.NewGuid().ToString("N");

        [Fact]
        public void A_second_start_tells_the_running_app_to_show_itself()
        {
            Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows only");
            using var shown = new AutoResetEvent(false);
            using var first = new SingleInstance(name);
            using var second = new SingleInstance(name);
            using var third = new SingleInstance(name);

            Assert.Equal(SingleInstance.Start.First, first.Enter(() => shown.Set()));
            Assert.Equal(SingleInstance.Start.Shown, second.Enter(() => { }));
            Assert.True(shown.WaitOne(5000));
            Assert.Equal(SingleInstance.Start.Shown, third.Enter(() => { }));
            Assert.True(shown.WaitOne(5000));
        }

        [Fact]
        public void After_the_app_has_ended_it_starts_again()
        {
            Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows only");
            using (var first = new SingleInstance(name)) { Assert.Equal(SingleInstance.Start.First, first.Enter(() => { })); }
            using var next = new SingleInstance(name);
            Assert.Equal(SingleInstance.Start.First, next.Enter(() => { }));
        }

        [Fact]
        public void Another_name_is_another_app()
        {
            Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows only");
            using var app = new SingleInstance(name);
            using var debug = new SingleInstance(name + "-dev");
            Assert.Equal(SingleInstance.Start.First, app.Enter(() => { }));
            Assert.Equal(SingleInstance.Start.First, debug.Enter(() => { }));
        }
    }
}
