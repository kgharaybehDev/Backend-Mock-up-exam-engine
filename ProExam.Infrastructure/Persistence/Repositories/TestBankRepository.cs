using ProExam.Domain.Entities;
using ProExam.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ProExam.Infrastructure.Persistence.Repositories;

public class TestBankRepository : BaseRepository<TestBank>, ITestBankRepository
{
    public TestBankRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IEnumerable<TestBank>> GetByCountryAsync(string country)
        => await _dbSet.Where(tb => tb.Country == country).ToListAsync();
}
