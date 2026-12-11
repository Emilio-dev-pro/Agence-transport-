using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using AgenceBus.Core.Data;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using AgenceBus.Core.Session;

namespace AgenceBus.Core.Services
{
    public class ParametreService
    {
        private readonly AppDbContext _context;
        private readonly JournalService? _journalService;

        public ParametreService(AppDbContext context, JournalService? journalService = null)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _journalService = journalService;
        }

        private static void VerifierAdmin()
        {
            var role = SessionManager.UtilisateurCourant?.Role;
            if (role != RoleUtilisateur.Admin)
            {
                throw new UnauthorizedAccessException("Action reservee a l'administrateur.");
            }
        }

        public async Task<ParametreAgence> ObtenirAsync()
        {
            var parametres = await _context.ParametresAgence
                .AsNoTracking()
                .FirstOrDefaultAsync();

            if (parametres != null)
            {
                return parametres;
            }

            // Cree une ligne par defaut si absente
            var defaut = new ParametreAgence
            {
                NomAgence = "Agence Bus",
                Adresse = "",
                Telephone = "",
                Email = "",
                NumeroContribuable = "",
                RegistreCommerce = "",
                Devise = "FCFA",
                TauxTaxe = 0m,
                DelaiExpirationAvantDepartHeures = 2,
                DelaiDernierMinuteMinutes = 30,
                MargeEntreVoyagesHeures = 2,
                ConditionsGenerales = ""
            };

            _context.ParametresAgence.Add(defaut);
            await _context.SaveChangesAsync();
            return defaut;
        }

        public async Task<ParametreAgence> EnregistrerAsync(ParametreAgence miseAJour)
        {
            VerifierAdmin();

            if (miseAJour == null)
            {
                throw new ArgumentNullException(nameof(miseAJour));
            }

            if (string.IsNullOrWhiteSpace(miseAJour.NomAgence))
            {
                throw new ArgumentException("Le nom de l'agence est obligatoire.");
            }

            if (miseAJour.TauxTaxe < 0 || miseAJour.TauxTaxe > 100)
            {
                throw new ArgumentException("Le taux de taxe doit etre compris entre 0 et 100.");
            }

            if (miseAJour.DelaiExpirationAvantDepartHeures < 0 ||
                miseAJour.DelaiDernierMinuteMinutes < 0 ||
                miseAJour.MargeEntreVoyagesHeures < 0)
            {
                throw new ArgumentException("Les delais et marges ne peuvent pas etre negatifs.");
            }

            var existant = await _context.ParametresAgence.FirstOrDefaultAsync();

            if (existant == null)
            {
                miseAJour.Id = 1;
                _context.ParametresAgence.Add(miseAJour);
                await _context.SaveChangesAsync();
                existant = miseAJour;
            }
            else
            {
                existant.NomAgence = miseAJour.NomAgence.Trim();
                existant.Adresse = miseAJour.Adresse?.Trim() ?? string.Empty;
                existant.Telephone = miseAJour.Telephone?.Trim() ?? string.Empty;
                existant.Email = miseAJour.Email?.Trim() ?? string.Empty;
                existant.NumeroContribuable = miseAJour.NumeroContribuable?.Trim() ?? string.Empty;
                existant.RegistreCommerce = miseAJour.RegistreCommerce?.Trim() ?? string.Empty;
                existant.Devise = string.IsNullOrWhiteSpace(miseAJour.Devise) ? "FCFA" : miseAJour.Devise.Trim();
                existant.TauxTaxe = miseAJour.TauxTaxe;
                existant.DelaiExpirationAvantDepartHeures = miseAJour.DelaiExpirationAvantDepartHeures;
                existant.DelaiDernierMinuteMinutes = miseAJour.DelaiDernierMinuteMinutes;
                existant.MargeEntreVoyagesHeures = miseAJour.MargeEntreVoyagesHeures;
                existant.ConditionsGenerales = miseAJour.ConditionsGenerales?.Trim() ?? string.Empty;

                if (miseAJour.Logo != null)
                {
                    existant.Logo = miseAJour.Logo;
                }

                await _context.SaveChangesAsync();
            }

            if (_journalService != null)
            {
                await _journalService.Enregistrer(
                    SessionManager.UtilisateurCourant?.Id,
                    "MODIFICATION_PARAMETRES",
                    "ParametreAgence",
                    existant.Id,
                    $"Mise a jour des parametres de l'agence '{existant.NomAgence}'"
                );
            }

            return existant;
        }
    }
}