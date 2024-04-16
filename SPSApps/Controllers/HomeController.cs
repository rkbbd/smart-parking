using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NuGet.Protocol.Plugins;
using SPSApps.Models;
using SPSApps.Models.Parking;
using SPSApps.Models.Register;
using System;
using System.Diagnostics;
using System.Xml.Schema;

namespace SPSApps.Controllers
{
    public class HomeController : Controller
    {
        private readonly DatabaseEntity _context;
        private ISession _session;
        public HomeController(DatabaseEntity context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _session = httpContextAccessor.HttpContext.Session;
        }

        public IActionResult Index()
        {
            var email = _session.GetString("email");
            if (email == null)
            {
                return RedirectToAction("Login", "Users", new { login = true });
            }

            var allLocation = _context.Buildings.Where(f => f.Status == 1).ToList();//For map marking
            TimeZoneInfo bdTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Bangladesh Standard Time");
            var parkings = _context.RequestParkings
            .Where(f => f.RequestUserEmail == email && f.IsPaid == false)
            .Take(3)
            .Select(m => new RequestParkingModelDTO()
            {
                AccessTime = m.AccessTime,
                Fair = m.Fair,
                Building = m.Building,
                IsActive = m.IsActive,
                BuildingId = m.BuildingId,
                CreatedBy = m.CreatedBy,
                CreatedDate = m.CreatedDate,
                Hour = m.Hour,
                Id = m.Id,
                IsPaid = m.IsPaid,
                RequestUserEmail = m.RequestUserEmail,
                Status = m.Status,
                durationHour = (DateTime.Now - m.AccessTime).Hours < 0 ? 0 : (DateTime.Now - m.AccessTime).Hours,
                durationMinute = (DateTime.Now - m.AccessTime).Minutes < 0 ? 0 : (DateTime.Now - m.AccessTime).Minutes,
                AccessTimeBDT = TimeZoneInfo.ConvertTimeFromUtc(m.AccessTime, bdTimeZone), // Using the local variable
                TotalFair = (m.Fair * (DateTime.Now - m.AccessTime).Hours) < 0 ? 0 : m.Fair * (DateTime.Now - m.AccessTime).Hours,
            })
            .ToList();//show max 3 

           
            return View(new HomeDTO(email, allLocation, parkings));
        }


        // GET: Buildings/Create
        public IActionResult AddBuilding()
        {
            var email = _session.GetString("email");
            if (email == null)
            {
                return RedirectToAction("Login", "Users", new { login = true });
            }
            var building = _context.Buildings.FirstOrDefault(f => f.email == email && f.Status == 1);
            if (building != null)
            {
                return RedirectToAction("OwnerDashboard", "Home", new { login = true });
            }
            return View(new BuildingDTO("", "", 0, 0, 0, 0, 0));
        }

        // POST: Buildings/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddBuilding([Bind("Latitude,Longitude,TotalAvailableParking,FairPerParking, Info, EmergencyFairPerParking")] Building building)
        {
            building.email = _session.GetString("email");
            building.Status = 1;
            _context.Add(building);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index), "Home");
        }


        public async Task<IActionResult> OwnerDashboard()
        {
            var email = _session.GetString("email");

            var databaseEntity = _context.RequestParkings.Include(r => r.Building).Where(f => f.Building.email == email && f.IsActive == 0 && f.Status == 1).Take(5);
            TimeZoneInfo bdTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Bangladesh Standard Time");
            List<RequestParkingModelDTO> reqHistory = _context.RequestParkings.Include(r => r.Building).Where(f => f.Building.email == email && f.IsActive == 1 && f.Status == 1).Select(m => new RequestParkingModelDTO()
            {
                AccessTime = m.AccessTime,
                Fair = m.Fair,
                Building = m.Building,
                IsActive = m.IsActive,
                BuildingId = m.BuildingId,
                CreatedBy = m.CreatedBy,
                CreatedDate = m.CreatedDate,
                Hour = m.Hour,
                Id = m.Id,
                IsPaid = m.IsPaid,
                RequestUserEmail = m.RequestUserEmail,
                Status = m.Status,
                durationHour = (DateTime.Now - m.AccessTime).Hours,
                durationMinute = (DateTime.Now - m.AccessTime).Minutes,
                AccessTimeBDT = TimeZoneInfo.ConvertTimeFromUtc(m.AccessTime, bdTimeZone), // Using the local variable
                TotalFair = m.Fair * (DateTime.Now - m.AccessTime).Hours,
            }).ToList();

            List<RequestParkingModelDTO> data = await databaseEntity.Select(m => new RequestParkingModelDTO()
            {
                AccessTime = m.AccessTime,
                Fair = m.Fair,
                Building = m.Building,
                IsActive = m.IsActive,
                BuildingId = m.BuildingId,
                CreatedBy = m.CreatedBy,
                CreatedDate = m.CreatedDate,
                Hour = m.Hour,
                Id = m.Id,
                IsPaid = m.IsPaid,
                RequestUserEmail = m.RequestUserEmail,
                Status = m.Status,
                durationHour = (DateTime.Now - m.AccessTime).Hours,
                durationMinute = (DateTime.Now - m.AccessTime).Minutes,
                AccessTimeBDT = TimeZoneInfo.ConvertTimeFromUtc(m.AccessTime, bdTimeZone), // Using the local variable
                TotalFair = m.Fair * (DateTime.Now - m.AccessTime).Hours,
            }).ToListAsync();


            return View(new RequestParkingDTO(data, reqHistory));
        }




        public async Task<IActionResult> EditRequestParking(int? id)
        {
            if (id == null || _context.Buildings == null)
            {
                return NotFound();
            }

            var building = await _context.RequestParkings.FindAsync(id);
            building.IsActive = 1;
            building.AccessTime = DateTime.Now;
            _context.Update(building);
            _context.SaveChanges();

            return RedirectToAction("OwnerDashboard");
        }

        public async Task<IActionResult> CompleteParking(int? id)
        {
            if (id == null || _context.Buildings == null)
            {
                return NotFound();
            }

            var building = await _context.RequestParkings.FindAsync(id);
            building.IsPaid = true;
            if(building.IsActive == 0)
            {
                _context.Remove(building);
            }
            else
            {
                _context.Update(building);
            }
            _context.SaveChanges();

            return RedirectToAction("Index");
        }


        public async Task<IActionResult> CancelRequestParking(int? id)
        {
            if (id == null || _context.Buildings == null)
            {
                return NotFound();
            }

            var building = await _context.RequestParkings.FindAsync(id);
            //building.Status = 2;
            _context.Remove(building);
            _context.SaveChanges();
            if (building == null)
            {
                return NotFound();
            }
            return RedirectToAction("OwnerDashboard");
        }


        public IActionResult Confirm(int emergency, int request)
        {
            var email = _session.GetString("email");
            var requestLocation = _context.Buildings.FirstOrDefault(f => (f.Id == emergency || f.Id == request) && f.Status == 1);

            var requestedCar = _context.RequestParkings.Where(f => f.IsPaid == false && f.IsActive == 1 && f.Status == 1 && f.BuildingId == requestLocation.Id).ToList();

            if (requestLocation == null || email == null)
            {
                return RedirectToAction("Index", "Home", new { login = true });
            }

            var isAvailable = requestLocation.TotalAvailableParking > requestedCar.Count();
            var totalWaitingHour = requestedCar.Sum(f => f.Hour);
            var minWaitingTime = requestedCar.Any() ? requestedCar.Select(f => { f.AccessTime = f.AccessTime.AddHours(totalWaitingHour); return f; }).Min(j => j.AccessTime) : DateTime.Now;
            var TotalMinutes = (minWaitingTime - DateTime.Now).TotalMinutes;

            return View(new ConfirmDTO(email, requestLocation, emergency >= 1 ? 1 : 0, isAvailable ? 1 : 0, TotalMinutes));
        }

        [HttpPost]
        public IActionResult Confirm([Bind("Id, IsEmergency, Hour, WaitingTime, IsAvailable")] ParkingRequest parkingRequest)
        {
            var email = _session.GetString("email");
            var allLocation = _context.Buildings.FirstOrDefault(f => f.Id == parkingRequest.Id);

            _context.RequestParkings.Add(new RequestParking()
            {
                AccessTime = parkingRequest.IsAvailable == 1 ?  DateTime.Now : DateTime.Now.AddMinutes(parkingRequest.WaitingTime),
                IsActive = parkingRequest.IsEmergency,
                BuildingId = allLocation.Id,
                Fair = parkingRequest.IsEmergency == 1 ? allLocation.EmergencyFairPerParking : allLocation.FairPerParking,
                Hour = parkingRequest.Hour > 0 ? parkingRequest.Hour : 1,
                RequestUserEmail = email,
                Status = 1
            });

            _context.SaveChanges();

            return RedirectToAction("Index", "Home", new { login = true });
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginDTO login)
        {
            var user = await _context.Users.FirstOrDefaultAsync(f => (f.Email == login.UserName || f.PhoneNumber == login.UserName) && f.Password == login.Password);
            ViewBag.notFound = user == null;
            return View();
        }
    }
}