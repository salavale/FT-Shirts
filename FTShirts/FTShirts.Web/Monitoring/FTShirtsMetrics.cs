using System.Diagnostics.Metrics;

namespace FTShirts.Web.Monitoring
{
    // Business metrics of the shop. They are exported by OpenTelemetry (meter "FTShirts")
    // together with the HTTP, runtime and database metrics, and can be seen live at /metrics.
    public sealed class FTShirtsMetrics
    {
        public const string MeterName = "FTShirts";

        private readonly Counter<long> _logins;
        private readonly Counter<long> _registrations;
        private readonly Counter<long> _cartItemsAdded;
        private readonly Counter<long> _shirtsListed;
        private int _activeUsers;

        public FTShirtsMetrics(IMeterFactory meterFactory)
        {
            Meter meter = meterFactory.Create(MeterName);

            _logins = meter.CreateCounter<long>(
                "ftshirts.user.logins",
                unit: "{login}",
                description: "Number of login attempts, tagged with result=success|failure.");

            _registrations = meter.CreateCounter<long>(
                "ftshirts.user.registrations",
                unit: "{registration}",
                description: "Number of sign-up attempts, tagged with result=success|username_taken.");

            _cartItemsAdded = meter.CreateCounter<long>(
                "ftshirts.cart.items_added",
                unit: "{item}",
                description: "Number of shirts added to shopping carts.");

            _shirtsListed = meter.CreateCounter<long>(
                "ftshirts.catalogue.shirts_listed",
                unit: "{shirt}",
                description: "Number of second-hand shirts put up for sale by users.");

            meter.CreateObservableGauge(
                "ftshirts.users.active",
                () => Volatile.Read(ref _activeUsers),
                unit: "{user}",
                description: "Number of users currently logged in.");
        }

        public void RecordLogin(bool success)
        {
            _logins.Add(1, new KeyValuePair<string, object?>("result", success ? "success" : "failure"));
        }

        public void RecordRegistration(bool success)
        {
            _registrations.Add(1, new KeyValuePair<string, object?>("result", success ? "success" : "username_taken"));
        }

        public void RecordCartItemAdded()
        {
            _cartItemsAdded.Add(1);
        }

        public void RecordShirtListed()
        {
            _shirtsListed.Add(1);
        }

        // Called after every login/logout with the value kept by the UserService.
        public void SetActiveUsers(int count)
        {
            Volatile.Write(ref _activeUsers, count);
        }
    }
}
