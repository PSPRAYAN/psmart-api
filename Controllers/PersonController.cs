using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalApp.DAL;
using PersonalApp.Model;
using System;

namespace PersonalApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PersonController : ControllerBase
    {
        private readonly AppDbContext _appDbContext;

        public PersonController (AppDbContext appDbContext)
        {
            _appDbContext = appDbContext;
        }
        [HttpGet("Get")]
        public IActionResult Get()
        {
            return Ok(_appDbContext.Persons.ToList());
        }

        [HttpPost]
        [Route("SavePerson")]
        public IActionResult SavePerson(Persons person)
        {
            try
            {
                _appDbContext.Persons.Add(person);
                _appDbContext.SaveChanges();

                return Ok("Saved Successfully");
            }
            catch (Exception ex)
            {
                return BadRequest(ex.ToString());
            }
        }

        [HttpPost("signup")]
        public IActionResult Signup(User user)
        {
            _appDbContext.Users.Add(user);

            _appDbContext.SaveChanges();

            return Ok("User Registered");
        }
        //public IActionResult Index()
        //{
        //    return View();
        //}
    }
}
