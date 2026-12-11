using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using AgenceBus.Core.Data;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using AgenceBus.Core.Session;

namespace AgenceBus.Core.Services
{
    public class VilleService
    {
        private readonly AppDbContext _context;
        private readonly JournalService? _journalService;

        public VilleService(AppDbContext context, JournalService? journalService = null)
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

        public async Task<List<Ville>> ListerAsync(string? recherche = null)
        {
            IQueryable<Ville> query = _context.Villes.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(recherche))
            {
                string terme = recherche.Trim().ToLowerInvariant();
                query = query.Where(v => v.Nom.ToLower().Contains(terme));
            }

            return await query
                .OrderBy(v => v.Nom)
                .ToListAsync();
        }

        public async Task<Ville?> ObtenirParIdAsync(int id)
        {
            return await _context.Villes
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == id);
        }

        public async Task<Ville> CreerAsync(string nom, double posX, double posY)
        {
            VerifierAdmin();

            if (string.IsNullOrWhiteSpace(nom))
            {
                throw new ArgumentException("Le nom de la ville est obligatoire.");
            }

            string nomPropre = nom.Trim();
            bool existe = await _context.Villes
                .AnyAsync(v => v.Nom.ToLower() == nomPropre.ToLower());

            if (existe)
            {
                throw new InvalidOperationException($"La ville '{nomPropre}' existe deja.");
            }

            var ville = new Ville
            {
                Nom = nomPropre,
                PosX = posX,
                PosY = posY
            };

            _context.Villes.Add(ville);
            await _context.SaveChangesAsync();

            if (_journalService != null)
            {
                await _journalService.Enregistrer(
                    SessionManager.UtilisateurCourant?.Id,
                    "CREATION_VILLE",
                    "Ville",
                    ville.Id,
                    $"Creation de la ville {ville.Nom} (X={ville.PosX}, Y={ville.PosY})"
                );
            }

            return ville;
        }

        public async Task<Ville> ModifierAsync(int id, string nom, double posX, double posY)
        {
            VerifierAdmin();

            if (string.IsNullOrWhiteSpace(nom))
            {
                throw new ArgumentException("Le nom de la ville est obligatoire.");
            }

            var ville = await _context.Villes.FirstOrDefaultAsync(v => v.Id == id);
            if (ville == null)
            {
                throw new KeyNotFoundException("Ville introuvable.");
            }

            string nomPropre = nom.Trim();
            bool doublon = await _context.Villes
                .AnyAsync(v => v.Id != id && v.Nom.ToLower() == nomPropre.ToLower());

            if (doublon)
            {
                throw new InvalidOperationException($"Une autre ville porte deja le nom '{nomPropre}'.");
            }

            ville.Nom = nomPropre;
            ville.PosX = posX;
            ville.PosY = posY;

            await _context.SaveChangesAsync();

            if (_journalService != null)
            {
                await _journalService.Enregistrer(
                    SessionManager.UtilisateurCourant?.Id,
                    "MODIFICATION_VILLE",
                    "Ville",
                    ville.Id,
                    $"Modification de la ville {ville.Nom} (X={ville.PosX}, Y={ville.PosY})"
                );
            }

            return ville;
        }

        public async Task MettreAJourPositionAsync(int id, double posX, double posY)
        {
            VerifierAdmin();

            var ville = await _context.Villes.FirstOrDefaultAsync(v => v.Id == id);
            if (ville == null)
            {
                throw new KeyNotFoundException("Ville introuvable.");
            }

            ville.PosX = posX;
            ville.PosY = posY;

            await _context.SaveChangesAsync();

            if (_journalService != null)
            {
                await _journalService.Enregistrer(
                    SessionManager.UtilisateurCourant?.Id,
                    "POSITION_CARTE_VILLE",
                    "Ville",
                    ville.Id,
                    $"Position mise a jour pour {ville.Nom} : ({posX}, {posY})"
                );
            }
        }
    }
}