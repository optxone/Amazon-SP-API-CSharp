using FikaAmazonAPI;
using FikaAmazonAPI.AmazonSpApiSDK.Models.Token;
using FikaAmazonAPI.Utils;
using static FikaAmazonAPI.AmazonSpApiSDK.Models.Token.CacheTokenData;

namespace Tests
{
    /// <summary>
    /// A fail-fast copy of a credential (no in-place throttle retries) must still pace with the original: same rate-limit
    /// buckets, same access-token cache. Otherwise a second bucket set would double the request rate Amazon sees.
    /// </summary>
    [TestFixture]
    public class AmazonCredentialCloneTests
    {
        private static AmazonCredential Original() => new AmazonCredential
        {
            ClientId = "client", ClientSecret = "secret", RefreshToken = "refresh",
            MarketPlaceID = "ATVPDKIKX0DER", SellerID = "seller", IsActiveLimitRate = true,
            Environment = Constants.Environments.Sandbox, MaxThrottledRetryCount = 3, IsDebugMode = true,
        };

        [Test]
        public void Clone_SharesTheRateLimitBuckets_SameInstance()
        {
            var original = Original();
            var clone = original.CloneSharingRateLimits(0);

            Assert.That(clone.UsagePlansTimings, Is.SameAs(original.UsagePlansTimings));
            Assert.That(clone, Is.Not.SameAs(original));
        }

        [Test]
        public void Clone_SharesTheTokenCache_BothWays()
        {
            var original = Original();
            var clone = original.CloneSharingRateLimits(0);
            var token = new TokenResponse { access_token = "atz-1", expires_in = 3600, date_Created = DateTime.UtcNow };

            original.SetToken(TokenDataType.Normal, token);
            Assert.That(clone.GetToken(TokenDataType.Normal)?.access_token, Is.EqualTo("atz-1"));

            var refreshed = new TokenResponse { access_token = "atz-2", expires_in = 3600, date_Created = DateTime.UtcNow };
            clone.SetToken(TokenDataType.Normal, refreshed);
            Assert.That(original.GetToken(TokenDataType.Normal)?.access_token, Is.EqualTo("atz-2"));
        }

        [Test]
        public void Clone_HasItsOwnRetryCount_AndCopiesTheSettings_LeavingTheOriginalAlone()
        {
            var original = Original();
            var clone = original.CloneSharingRateLimits(0);

            Assert.That(clone.MaxThrottledRetryCount, Is.EqualTo(0));
            Assert.That(original.MaxThrottledRetryCount, Is.EqualTo(3));
            Assert.That(clone.ClientId, Is.EqualTo("client"));
            Assert.That(clone.ClientSecret, Is.EqualTo("secret"));
            Assert.That(clone.RefreshToken, Is.EqualTo("refresh"));
            Assert.That(clone.MarketPlaceID, Is.EqualTo("ATVPDKIKX0DER"));
            Assert.That(clone.SellerID, Is.EqualTo("seller"));
            Assert.That(clone.IsActiveLimitRate, Is.True);
            Assert.That(clone.Environment, Is.EqualTo(Constants.Environments.Sandbox));
            Assert.That(clone.IsDebugMode, Is.True);
        }

        [Test]
        public void Clone_NegativeRetryCount_IsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Original().CloneSharingRateLimits(-1));
        }
    }
}
