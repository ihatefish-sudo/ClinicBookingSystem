using Microsoft.Owin;
using Owin;

[assembly: OwinStartupAttribute(typeof(ClinicBookingSystem.Startup))]
namespace ClinicBookingSystem
{
    public partial class Startup
    {
        public void Configuration(IAppBuilder app)
        {
           
        }
    }
}
