using System.Diagnostics.Metrics;
using FTShirts.Web.Monitoring;
using Microsoft.Extensions.DependencyInjection;

namespace FTShirts.Tests.Unit
{
    public class FTShirtsMetricsTests : IDisposable
    {
        private readonly ServiceProvider _services;
        private readonly IMeterFactory _meterFactory;
        private readonly FTShirtsMetrics _metrics;
        private readonly MeterListener _listener = new();
        private readonly List<(string Instrument, long Value, string? Result)> _measurements = new();
        private int _lastActiveUsers = -1;

        public FTShirtsMetricsTests()
        {
            _services = new ServiceCollection().AddMetrics().BuildServiceProvider();
            _meterFactory = _services.GetRequiredService<IMeterFactory>();
            _metrics = new FTShirtsMetrics(_meterFactory);

            // Only listen to the instruments created by this test's FTShirtsMetrics instance.
            _listener.InstrumentPublished = (instrument, listener) =>
            {
                if (instrument.Meter.Name == FTShirtsMetrics.MeterName && ReferenceEquals(instrument.Meter.Scope, _meterFactory))
                {
                    listener.EnableMeasurementEvents(instrument);
                }
            };

            _listener.SetMeasurementEventCallback<long>((instrument, value, tags, state) =>
            {
                string? result = null;
                foreach (var tag in tags)
                {
                    if (tag.Key == "result")
                    {
                        result = tag.Value?.ToString();
                    }
                }

                _measurements.Add((instrument.Name, value, result));
            });

            _listener.SetMeasurementEventCallback<int>((instrument, value, tags, state) =>
            {
                if (instrument.Name == "ftshirts.users.active")
                {
                    _lastActiveUsers = value;
                }
            });

            _listener.Start();
        }

        [Theory]
        [InlineData(true, "success")]
        [InlineData(false, "failure")]
        public void RecordLogin_AddsOneLoginTaggedWithTheResult(bool success, string expectedResult)
        {
            _metrics.RecordLogin(success);

            var measurement = Assert.Single(_measurements);
            Assert.Equal("ftshirts.user.logins", measurement.Instrument);
            Assert.Equal(1, measurement.Value);
            Assert.Equal(expectedResult, measurement.Result);
        }

        [Theory]
        [InlineData(true, "success")]
        [InlineData(false, "username_taken")]
        public void RecordRegistration_AddsOneRegistrationTaggedWithTheResult(bool success, string expectedResult)
        {
            _metrics.RecordRegistration(success);

            var measurement = Assert.Single(_measurements);
            Assert.Equal("ftshirts.user.registrations", measurement.Instrument);
            Assert.Equal(expectedResult, measurement.Result);
        }

        [Fact]
        public void RecordCartItemAdded_IncrementsTheCartCounter()
        {
            _metrics.RecordCartItemAdded();
            _metrics.RecordCartItemAdded();

            Assert.Equal(2, _measurements.Where(m => m.Instrument == "ftshirts.cart.items_added").Sum(m => m.Value));
        }

        [Fact]
        public void RecordShirtListed_IncrementsTheListedShirtsCounter()
        {
            _metrics.RecordShirtListed();

            var measurement = Assert.Single(_measurements);
            Assert.Equal("ftshirts.catalogue.shirts_listed", measurement.Instrument);
            Assert.Equal(1, measurement.Value);
        }

        [Fact]
        public void ActiveUsersGauge_ReportsTheLastValueSet()
        {
            _metrics.SetActiveUsers(3);
            _listener.RecordObservableInstruments();
            Assert.Equal(3, _lastActiveUsers);

            _metrics.SetActiveUsers(1);
            _listener.RecordObservableInstruments();
            Assert.Equal(1, _lastActiveUsers);
        }

        public void Dispose()
        {
            _listener.Dispose();
            _services.Dispose();
        }
    }
}
