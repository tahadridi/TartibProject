📊 Vue d'ensemble du projet
Tartib est un système de gestion de file d'attente/queue moderne pour '.NET 10' basé sur une architecture Razor Pages + MVC avec SignalR pour les notifications en temps réel.
---
🎯 Fonctionnalités principales
1️⃣ Gestion des Tickets
•	✅ Création de tickets : citoyens générant des numéros de ticket uniques avec QR Code
•	✅ Suivi en direct : position dans la file et temps d'attente estimé
•	✅ Réservations à distance : flag IsReservation et champs de temps programmé (ScheduledTime)
•	✅ Token unique : chaque ticket génère un jeton pour suivi sécurisé
•	✅ Email optionnel : notifications par email envoyées au créateur du ticket
2️⃣ Status des tickets
Les tickets passent par plusieurs états :
•	🕐 Waiting (En attente)
•	📢 Called (Appelé)
•	⏳ InProgress (En cours)
•	✅ Completed (Terminé)
•	❌ Cancelled (Annulé)
•	👤 Absent (Absent - après vérification d'absence)
3️⃣ Gestion des Guichets (Counters)
•	✅ Chaque guichet est lié à un service
•	✅ État ouvert/fermé : IsOpen (toggle en temps réel)
•	✅ Ticket courant : CurrentTicket attaché au guichet
•	✅ Affichage des guichets actifs en temps réel
4️⃣ Services
•	✅ Catégorisation des services (RH, Finance, Impôts, etc.)
•	✅ Préfixe personnalisé : chaque service a son propre code (A, B, C...)
•	✅ Temps moyen de traitement : AverageProcessingTime pour estimer les délais
•	✅ Activation/désactivation des services
5️⃣ Dashboard Administrateur
•	📈 Statistiques en temps réel :
•	Total tickets du jour
•	Tickets en attente
•	Tickets terminés/annulés
•	Temps moyen d'attente
•	📊 Graphique horaire : flux de tickets par heure
•	📋 Historique complet : filtrable par date (derniers 7 jours par défaut)
•	🔍 Détails des tickets : tableau avec durée de traitement, guichet, heure
6️⃣ Dashboard Agent
•	🎮 Interface opérationnelle :
•	CallNext : appeler le prochain ticket en file
•	Complete : marquer un ticket comme terminé
•	MarkAbsent : marquer comme absent (après vérification)
•	ToggleCounter : ouvrir/fermer le guichet
•	📞 Notifications email aux clients quand ils sont appelés
7️⃣ Écran d'Affichage Public
•	📺 Queue Display : affichage en direct des tickets appelés aux guichets
•	🔄 Mises à jour en temps réel via SignalR
8️⃣ Gestion des Réservations
•	✅ Validation des réservations (service ReservationValidationService)
•	✅ Tickets réservés à distance avec heure programmée
•	⏰ Vérification d'absence pour les réservations
9️⃣ Services de Base
•	📧 EmailService : envoi de confirmations et notifications
•	🔔 QueueNotificationService : mises à jour temps réel (SignalR)
•	🎟️ TicketService : logique métier complète (création, suivi, statuts)
•	⏰ DailyResetService : réinitialisation quotidienne des données
•	⚠️ AbsenceCheckService : vérification automatique des absences 5min
•	⚠️ RecallService:rappeler la derniere absent  
🔟 Authentification & Sécurité
•	🔐 Identity Framework : gestion des utilisateurs
•	👤 Rôles : Admin et Agent
•	✅ Contrôles d'accès par rôle ([Authorize(Roles = "Admin")])

1️⃣1️⃣ Notifications en Temps Réel
•	🔌 SignalR Hub (QueueHub) : push updates instantanés
•	📱 Tickets appelés notifiés en direct
•	🔄 File d'attente mise à jour dynamiquement
