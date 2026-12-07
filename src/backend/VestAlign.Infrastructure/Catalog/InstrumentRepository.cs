using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VestAlign.Application.Features.Catalog;
using VestAlign.Domain.Catalog;
using VestAlign.Infrastructure.Persistence;

namespace VestAlign.Infrastructure.Catalog;

internal sealed class InstrumentRepository(VestAlignDbContext db) : IInstrumentRepository
{
    public async Task<IReadOnlyList<Instrument>> ListAllAsync(CancellationToken cancellationToken) =>
        await db.Set<Instrument>().ToListAsync(cancellationToken);

    public Task<Instrument?> GetByTickerAsync(Ticker ticker, CancellationToken cancellationToken) =>
        db.Set<Instrument>().SingleOrDefaultAsync(i => i.Ticker == ticker, cancellationToken);

    public void Add(Instrument instrument) => db.Set<Instrument>().Add(instrument);

    public string GetVersion(Instrument instrument) =>
        db.Entry(instrument).Property<uint>(InstrumentConfiguration.VersionProperty).CurrentValue.ToString(CultureInfo.InvariantCulture);
}
