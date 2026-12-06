// Aspire injects API_HTTPS / API_HTTP from .WithReference(api) in the AppHost.
const target = process.env.API_HTTPS || process.env.API_HTTP;

if (!target) {
  throw new Error(
    'API endpoint is not configured. Run the app through Aspire (pwsh scripts/dev-session.ps1 -StartAspire).',
  );
}

// The same paths the nginx entry container forwards (Brief #7), so the browser never needs CORS.
const api = { target, secure: false, changeOrigin: true };

module.exports = {
  '/api': api,
  '/health': api,
  '/alive': api,
  // Development sign-in only (ADR-0006); the Api maps it only when its development token issuer runs.
  '/dev/token': api,
};
