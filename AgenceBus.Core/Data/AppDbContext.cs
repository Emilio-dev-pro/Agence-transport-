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

    // Flotte et voyages
    public DbSet<Bus> Bus => Set<Bus>();
    public DbSet<Voyage> Voyages => Set<Voyage>();

    // Clients et réservations
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Passager> Passagers => Set<Passager>();

    // Factures, paiements, reçus
    public DbSet<Facture> Factures => Set<Facture>();
    public DbSet<Paiement> Paiements => Set<Paiement>();
    public DbSet<Recu> Recus => Set<Recu>();

    // Système
    public DbSet<Compteur> Compteurs => Set<Compteur>();
    public DbSet<JournalActivite> JournalActivites => Set<JournalActivite>();
    public DbSet<ParametreAgence> ParametresAgence => Set<ParametreAgence>();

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
        ConfigurerFlotte(modelBuilder);
        ConfigurerReservations(modelBuilder);
        ConfigurerFacturation(modelBuilder);
        ConfigurerSysteme(modelBuilder);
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

    // =========================================================================
    // FLOTTE ET VOYAGES
    // =========================================================================
    private static void ConfigurerFlotte(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Bus>(e =>
        {
            e.ToTable("Bus");
            e.Property(b => b.Immatriculation).HasMaxLength(20);
            e.HasIndex(b => b.Immatriculation).IsUnique();
        });

        modelBuilder.Entity<Voyage>(e =>
        {
            e.ToTable("Voyage");

            e.HasOne(v => v.Trajet)
                .WithMany(t => t.Voyages)
                .HasForeignKey(v => v.TrajetId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(v => v.Bus)
                .WithMany(b => b.Voyages)
                .HasForeignKey(v => v.BusId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(v => v.Chauffeur)
                .WithMany(c => c.Voyages)
                .HasForeignKey(v => v.ChauffeurId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    // =========================================================================
    // CLIENTS ET RÉSERVATIONS
    // =========================================================================
    private static void ConfigurerReservations(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Client>(e =>
        {
            e.ToTable("Client");
            e.Property(c => c.NomComplet).HasMaxLength(150);
            e.Property(c => c.Telephone).HasMaxLength(30);
            e.Property(c => c.NumeroCNI).HasMaxLength(50);
        });

        modelBuilder.Entity<Reservation>(e =>
        {
            e.ToTable("Reservation");
            e.Property(r => r.Reference).HasMaxLength(20);
            e.HasIndex(r => r.Reference).IsUnique();

            // Clé (Id, VoyageId) visée par Passager (voir plus bas).
            // Conséquence voulue : le VoyageId d'une réservation ne peut plus
            // changer une fois enregistrée (EF lève une exception).
            e.HasAlternateKey(r => new { r.Id, r.VoyageId });

            e.HasOne(r => r.Client)
                .WithMany(c => c.Reservations)
                .HasForeignKey(r => r.ClientId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Voyage)
                .WithMany(v => v.Reservations)
                .HasForeignKey(r => r.VoyageId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Utilisateur)
                .WithMany()
                .HasForeignKey(r => r.UtilisateurId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Passager>(e =>
        {
            e.ToTable("Passager");
            e.Property(p => p.NomComplet).HasMaxLength(150);
            e.Property(p => p.Telephone).HasMaxLength(30);
            e.Property(p => p.NumeroCNI).HasMaxLength(50);

            // Protection contre la double vente : voir schema.sql.
            // SiegeOccupe = NULL libère le siège (annulation / expiration).
            e.HasIndex(p => new { p.VoyageId, p.SiegeOccupe }).IsUnique();

            // Clé composée (ReservationId, VoyageId) : un passager est toujours
            // sur le voyage de sa réservation. EF recopie aussi automatiquement
            // le VoyageId de la réservation dans ses passagers.
            e.HasOne(p => p.Reservation)
                .WithMany(r => r.Passagers)
                .HasForeignKey(p => new { p.ReservationId, p.VoyageId })
                .HasPrincipalKey(r => new { r.Id, r.VoyageId })
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(p => p.Voyage)
                .WithMany(v => v.Passagers)
                .HasForeignKey(p => p.VoyageId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    // =========================================================================
    // FACTURES, PAIEMENTS, REÇUS
    // =========================================================================
    private static void ConfigurerFacturation(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Facture>(e =>
        {
            e.ToTable("Facture");
            e.Property(f => f.Numero).HasMaxLength(20);
            e.HasIndex(f => f.Numero).IsUnique();
            e.Property(f => f.TauxTaxe).HasPrecision(5, 2);
            e.Property(f => f.ContenuPdf).HasColumnType("longblob");

            // Clé (Id, ReservationId) visée par Paiement : on ne peut payer que
            // la facture de sa propre réservation.
            e.HasAlternateKey(f => new { f.Id, f.ReservationId });

            // Une seule facture par réservation
            e.HasOne(f => f.Reservation)
                .WithOne(r => r.Facture)
                .HasForeignKey<Facture>(f => f.ReservationId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(f => f.Utilisateur)
                .WithMany()
                .HasForeignKey(f => f.UtilisateurId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Paiement>(e =>
        {
            e.ToTable("Paiement");
            e.Property(p => p.ReferenceTransaction).HasMaxLength(100);

            // Un seul paiement par réservation
            e.HasOne(p => p.Reservation)
                .WithOne(r => r.Paiement)
                .HasForeignKey<Paiement>(p => p.ReservationId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(p => p.Facture)
                .WithMany()
                .HasForeignKey(p => new { p.FactureId, p.ReservationId })
                .HasPrincipalKey(f => new { f.Id, f.ReservationId })
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(p => p.Utilisateur)
                .WithMany()
                .HasForeignKey(p => p.UtilisateurId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Recu>(e =>
        {
            e.ToTable("Recu");
            e.Property(r => r.Numero).HasMaxLength(20);
            e.HasIndex(r => r.Numero).IsUnique();
            e.Property(r => r.ContenuPdf).HasColumnType("longblob");

            // Un seul reçu par paiement
            e.HasOne(r => r.Paiement)
                .WithOne(p => p.Recu)
                .HasForeignKey<Recu>(r => r.PaiementId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Utilisateur)
                .WithMany()
                .HasForeignKey(r => r.UtilisateurId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    // =========================================================================
    // SYSTÈME
    // =========================================================================
    private static void ConfigurerSysteme(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Compteur>(e =>
        {
            e.ToTable("Compteur");
            e.HasIndex(c => new { c.Type, c.Annee }).IsUnique();
        });

        modelBuilder.Entity<JournalActivite>(e =>
        {
            e.ToTable("JournalActivite");
            e.Property(j => j.Action).HasMaxLength(50);
            e.Property(j => j.Entite).HasMaxLength(50);
            e.Property(j => j.Details).HasColumnType("text");

            // Utilisateur facultatif : NULL pour les actions automatiques
            e.HasOne(j => j.Utilisateur)
                .WithMany()
                .HasForeignKey(j => j.UtilisateurId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ParametreAgence>(e =>
        {
            e.ToTable("ParametreAgence");

            // Une seule ligne, Id = 1 (pas d'auto-incrément dans schema.sql)
            e.Property(p => p.Id).ValueGeneratedNever();

            e.Property(p => p.NomAgence).HasMaxLength(150);
            e.Property(p => p.Adresse).HasMaxLength(255);
            e.Property(p => p.Telephone).HasMaxLength(50);
            e.Property(p => p.Email).HasMaxLength(150);
            e.Property(p => p.NumeroContribuable).HasMaxLength(50);
            e.Property(p => p.RegistreCommerce).HasMaxLength(50);
            e.Property(p => p.Logo).HasColumnType("longblob");
            e.Property(p => p.Devise).HasMaxLength(10);
            e.Property(p => p.TauxTaxe).HasPrecision(5, 2);
            e.Property(p => p.ConditionsGenerales).HasMaxLength(4000);
        });
    }
}
