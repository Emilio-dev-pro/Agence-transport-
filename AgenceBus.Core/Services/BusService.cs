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
    public class BusService
    {
        private readonly AppDbContext _context;
        private readonly JournalService? _journalService;

        public BusService(AppDbContext context, JournalService? journalService = null)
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

        public async Task<List<Bus>> ListerAsync(
            string? recherche = null,
            TypeBus? typeBus = null,
            StatutBus? statut = null,
            bool inclureInactifs = false)
        {
            IQueryable<Bus> query = _context.Buses.AsNoTracking();

            if (!inclureInactifs)
            {
                query = query.Where(b => b.Actif);
            }

            if (typeBus.HasValue)
            {
                query = query.Where(b => b.Type == typeBus.Value);
            }

            if (statut.HasValue)
            {
                query = query.Where(b => b.Statut == statut.Value);
            }

            if (!string.IsNullOrWhiteSpace(recherche))
            {
                string terme = recherche.Trim().ToLowerInvariant();
                query = query.Where(b => b.Immatriculation.ToLower().Contains(terme));
            }

            return await query
                .OrderBy(b => b.Immatriculation)
                .ToListAsync();
        }

        public async Task<Bus?> ObtenirParIdAsync(int id)
        {
            return await _context.Buses
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == id);
        }

        public async Task<Bus> CreerAsync(
            string immatriculation,
            TypeBus type,
            int capacite,
            StatutBus statut = StatutBus.Disponible)
        {
            VerifierAdmin();

            if (string.IsNullOrWhiteSpace(immatriculation))
            {
                throw new ArgumentException("L'immatriculation du bus est obligatoire.");
            }

            if (capacite <= 0)
            {
                throw new ArgumentException("La capacite du bus doit etre superieure a zero.");
            }

            string immatNormalisee = immatriculation.Trim().ToUpperInvariant();

            bool existe = await _context.Buses
                .AnyAsync(b => b.Immatriculation.ToUpper() == immatNormalisee);

            if (existe)
            {
                throw new InvalidOperationException($"Un bus avec l'immatriculation '{immatNormalisee}' existe deja.");
            }

            var bus = new Bus
            {
                Immatriculation = immatNormalisee,
                Type = type,
                Capacite = capacite,
                Statut = statut,
                Actif = true
            };

            _context.Buses.Add(bus);
            await _context.SaveChangesAsync();

            if (_journalService != null)
            {
                await _journalService.Enregistrer(
                    SessionManager.UtilisateurCourant?.Id,
                    "CREATION_BUS",
                    "Bus",
                    bus.Id,
                    $"Creation du bus {bus.Immatriculation} ({bus.Type}, {bus.Capacite} places)"
                );
            }

            return bus;
        }

        public async Task<Bus> ModifierAsync(
            int id,
            string immatriculation,
            TypeBus type,
            int capacite,
            StatutBus statut,
            bool actif)
        {
            VerifierAdmin();

            if (string.IsNullOrWhiteSpace(immatriculation))
            {
                throw new ArgumentException("L'immatriculation du bus est obligatoire.");
            }

            if (capacite <= 0)
            {
                throw new ArgumentException("La capacite du bus doit etre superieure a zero.");
            }

            var bus = await _context.Buses.FirstOrDefaultAsync(b => b.Id == id);
            if (bus == null)
            {
                throw new KeyNotFoundException("Bus introuvable.");
            }

            string immatNormalisee = immatriculation.Trim().ToUpperInvariant();

            bool doublon = await _context.Buses
                .AnyAsync(b => b.Id != id && b.Immatriculation.ToUpper() == immatNormalisee);

            if (doublon)
            {
                throw new InvalidOperationException($"Un autre bus utilise deja l'immatriculation '{immatNormalisee}'.");
            }

            // Si la capacite diminue, verifier qu'aucun voyage actif ou reservation n'exige plus de places
            if (capacite < bus.Capacite)
            {
                int siegeMaxReserve = await _context.Passagers
                    .Where(p => p.Voyage.BusId == id && p.SiegeOccupe != null)
                    .Select(p => (int?)p.NumeroSiege)
                    .MaxAsync() ?? 0;

                if (siegeMaxReserve > capacite)
                {
                    throw new InvalidOperationException(
                        $"Impossible de reduire la capacite a {capacite} : le siege {siegeMaxReserve} est deja reserve."
                    );
                }
            }

            bus.Immatriculation = immatNormalisee;
            bus.Type = type;
            bus.Capacite = capacite;
            bus.Statut = statut;
            bus.Actif = actif;

            await _context.SaveChangesAsync();

            if (_journalService != null)
            {
                await _journalService.Enregistrer(
                    SessionManager.UtilisateurCourant?.Id,
                    "MODIFICATION_BUS",
                    "Bus",
                    bus.Id,
                    $"Modification du bus {bus.Immatriculation} (Statut: {bus.Statut}, Actif: {bus.Actif})"
                );
            }

            return bus;
        }

        public async Task ChangerStatutAsync(int id, StatutBus nouveauStatut)
        {
            VerifierAdmin();

            var bus = await _context.Buses.FirstOrDefaultAsync(b => b.Id == id);
            if (bus == null)
            {
                throw new KeyNotFoundException("Bus introuvable.");
            }

            bus.Statut = nouveauStatut;
            await _context.SaveChangesAsync();

            if (_journalService != null)
            {
                await _journalService.Enregistrer(
                    SessionManager.UtilisateurCourant?.Id,
                    "CHANGEMENT_STATUT_BUS",
                    "Bus",
                    bus.Id,
                    $"Statut du bus {bus.Immatriculation} change en {nouveauStatut}"
                );
            }
        }

        public async Task DesactiverAsync(int id)
        {
            VerifierAdmin();

            var bus = await _context.Buses.FirstOrDefaultAsync(b => b.Id == id);
            if (bus == null)
            {
                throw new KeyNotFoundException("Bus introuvable.");
            }

            bus.Actif = false;
            await _context.SaveChangesAsync();

            if (_journalService != null)
            {
                await _journalService.Enregistrer(
                    SessionManager.UtilisateurCourant?.Id,
                    "DESACTIVATION_BUS",
                    "Bus",
                    bus.Id,
                    $"Desactivation du bus {bus.Immatriculation}"
                );
            }
        }
    }
}