// Proprietaire : Membre 4
using System;
using System.Threading.Tasks;
using AgenceBus.Core.Data;
using AgenceBus.Core.Models;

namespace AgenceBus.Core.Services;

public class JournalService
{
    private readonly AppDbContext _db;

    public JournalService(AppDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }
