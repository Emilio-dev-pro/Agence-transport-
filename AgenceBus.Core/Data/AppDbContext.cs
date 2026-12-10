// Propriétaire : Membre 1
// Contexte EF Core : fait le lien entre les Models et les tables de
// database/schema.sql. schema.sql est la RÉFÉRENCE : on ne génère PAS la base
// avec EF (pas de migrations, pas de EnsureCreated). Tout changement de table
// se fait d'abord dans schema.sql, puis ici.
//
// Utilisation dans un service (un contexte par opération, jamais partagé) :
//     await using var db = new AppDbContext();
//     var bus = await db.Bus.Where(b => b.Actif).ToListAsync();

using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace AgenceBus.Core.Data;

public class AppDbContext : DbContext
{
    // Version du serveur fixée (au lieu de AutoDetect) : pas de connexion
    // supplémentaire à chaque création de contexte.
    private static readonly MySqlServerVersion VersionServeur = new(new Version(8, 4, 0));

    private static DatabaseSettings? _settings;

    /// <summary>
    /// Configuration utilisée par tous les contextes. Si elle n'est pas
    /// fournie, appsettings.local.json est lu au premier besoin.
    /// </summary>
    public static DatabaseSettings Settings
    {
        get => _settings ??= DatabaseSettings.Charger();
        set => _settings = value;
    }

    public AppDbContext()
    {
    }

    // Pour les tests : options fournies de l'extérieur
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // Personnel et comptes
    public DbSet<Personnel> Personnel => Set<Personnel>();
    public DbSet<Utilisateur> Utilisateurs => Set<Utilisateur>();
    public DbSet<Chauffeur> Chauffeurs => Set<Chauffeur>();

    // Géographie et tarifs
    public DbSet<Ville> Villes => Set<Ville>();
    public DbSet<Trajet> Trajets => Set<Trajet>();
    public DbSet<ArretTrajet> ArretsTrajet => Set<ArretTrajet>();
    public DbSet<Tarif> Tarifs => Set<Tarif>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseMySql(Settings.ChaineConnexion, VersionServeur);
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Les colonnes ENUM de schema.sql contiennent le NOM de la valeur
        // ('Admin', 'Planifie'...) : on stocke les enums C# en texte.
        configurationBuilder.Properties<RoleUtilisateur>().HaveConversion<string>();
        configurationBuilder.Properties<PostePersonnel>().HaveConversion<string>();
        configurationBuilder.Properties<TypeBus>().HaveConversion<string>();
        configurationBuilder.Properties<StatutBus>().HaveConversion<string>();
        configurationBuilder.Properties<StatutChauffeur>().HaveConversion<string>();
        configurationBuilder.Properties<StatutVoyage>().HaveConversion<string>();
        configurationBuilder.Properties<StatutReservation>().HaveConversion<string>();
        configurationBuilder.Properties<StatutFacture>().HaveConversion<string>();
        configurationBuilder.Properties<ModePaiement>().HaveConversion<string>();
        configurationBuilder.Properties<TypeCompteur>().HaveConversion<string>();

        // schema.sql : DATETIME (à la seconde) et montants DECIMAL(12,2)
        configurationBuilder.Properties<DateTime>().HaveColumnType("datetime");
        configurationBuilder.Properties<decimal>().HavePrecision(12, 2);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigurerPersonnel(modelBuilder);
        ConfigurerGeographie(modelBuilder);
    }

    // =========================================================================
    // PERSONNEL ET COMPTES
    // =========================================================================
    private static void ConfigurerPersonnel(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Personnel>(e =>
        {
            e.ToTable("Personnel");
            e.Property(p => p.Nom).HasMaxLength(100);
            e.Property(p => p.Prenom).HasMaxLength(100);
            e.Property(p => p.Telephone).HasMaxLength(30);
        });

        modelBuilder.Entity<Utilisateur>(e =>
        {
            e.ToTable("Utilisateur");
            e.Property(u => u.NomUtilisateur).HasMaxLength(50);
            e.Property(u => u.MotDePasseHash).HasMaxLength(100);
            e.HasIndex(u => u.NomUtilisateur).IsUnique();

            // Un seul compte par personne
            e.HasOne(u => u.Personnel)
                .WithOne(p => p.Utilisateur)
                .HasForeignKey<Utilisateur>(u => u.PersonnelId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Chauffeur>(e =>
        {
            e.ToTable("Chauffeur");
            e.Property(c => c.NumeroPermis).HasMaxLength(50);
            e.HasIndex(c => c.NumeroPermis).IsUnique();

            // Une seule fiche chauffeur par personne
            e.HasOne(c => c.Personnel)
                .WithOne(p => p.Chauffeur)
                .HasForeignKey<Chauffeur>(c => c.PersonnelId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    // =========================================================================
    // GÉOGRAPHIE ET TARIFS
    // =========================================================================
    private static void ConfigurerGeographie(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Ville>(e =>
        {
            e.ToTable("Ville");
            e.Property(v => v.Nom).HasMaxLength(100);
            e.HasIndex(v => v.Nom).IsUnique();
        });

        modelBuilder.Entity<Trajet>(e =>
        {
            e.ToTable("Trajet");
            e.Property(t => t.DistanceKm).HasPrecision(8, 2);

            // Deux liens vers Ville : sans liste inverse côté Ville
            e.HasOne(t => t.VilleDepart)
                .WithMany()
                .HasForeignKey(t => t.VilleDepartId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(t => t.VilleArrivee)
                .WithMany()
                .HasForeignKey(t => t.VilleArriveeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ArretTrajet>(e =>
        {
            e.ToTable("ArretTrajet");
            e.Property(a => a.DistanceDepuisDepartKm).HasPrecision(8, 2);
            e.HasIndex(a => new { a.TrajetId, a.Ordre }).IsUnique();

            e.HasOne(a => a.Trajet)
                .WithMany(t => t.Arrets)
                .HasForeignKey(a => a.TrajetId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.Ville)
                .WithMany()
                .HasForeignKey(a => a.VilleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Tarif>(e =>
        {
            e.ToTable("Tarif");
            e.HasIndex(t => new { t.TrajetId, t.TypeBus }).IsUnique();

            e.HasOne(t => t.Trajet)
                .WithMany(tr => tr.Tarifs)
                .HasForeignKey(t => t.TrajetId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
