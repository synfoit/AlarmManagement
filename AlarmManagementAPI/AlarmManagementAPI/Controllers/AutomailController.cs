using AlarmManagementAPI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using AlarmManagementAPI.Services.Automail;

namespace AlarmManagementAPI.Controllers
{
    // ---------------------------------------------------------------------
    // Interface the controller depends on. Put it next to your repository
    // class (which must implement it) and register it in Program.cs:
    //     builder.Services.AddScoped<IAutomailRepository, AutomailRepository>();
    // Replace the names with your real repository class / namespace.
    // ---------------------------------------------------------------------
    // public interface IAutomailRepository
    // {
    //     AutomailDetail save(AutomailDetail automail);
    //     AutomailDetail Get(int id);
    //     List<AutomailDetail> GetAll();
    //     void Remove(int id);
    // }

    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // the repository reads the "UserId" claim, so callers must be authenticated
    public class AutomailController : ControllerBase
    {
        private readonly IAutomailService _repository;
        private readonly ILogger<AutomailController> _logger;

        public AutomailController(IAutomailService repository, ILogger<AutomailController> logger)
        {
            _repository = repository;
            _logger = logger;
        }

        // GET api/automail
        [HttpGet("GetAllAutoMailCofig")]
        [ProducesResponseType(typeof(List<AutomailDetail>), StatusCodes.Status200OK)]
        public ActionResult<List<AutomailDetail>> GetAll()
        {
            return Ok(_repository.GetAll());
        }

        // GET api/automail/5
        [HttpGet("GetAutoMailConfigById")]
        [ProducesResponseType(typeof(AutomailDetail), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<AutomailDetail> Get(int id)
        {
            var automail = _repository.Get(id);
            if (automail == null)
                return NotFound($"Automail {id} not found.");

            return Ok(automail);
        }

        // POST api/automail
        [HttpPost("AddAutoMailConfig")]
        [ProducesResponseType(typeof(AutomailDetail), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public ActionResult<AutomailDetail> Create([FromBody] AutomailDetail automail)
        {
            var error = Validate(automail, requirePassword: true);
            if (error != null)
                return BadRequest(error);

            automail.Id = 0; // force an insert, whatever the client sent

            var saved = _repository.save(automail);
            return CreatedAtAction(nameof(Get), new { id = saved.Id }, HidePassword(saved));
        }

        // PUT api/automail/5
        [HttpPut("{id:int}")]
        [ProducesResponseType(typeof(AutomailDetail), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<AutomailDetail> Update(int id, [FromBody] AutomailDetail automail)
        {
            if (automail != null && automail.Id != 0 && automail.Id != id)
                return BadRequest("Id in the URL does not match the Id in the body.");

            var error = Validate(automail, requirePassword: false); // blank password = keep stored one
            if (error != null)
                return BadRequest(error);

            automail.Id = id;

            try
            {
                var saved = _repository.save(automail);
                return Ok(HidePassword(saved));
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
            {
                return NotFound(ex.Message);
            }
        }


        [HttpGet("GetReportList")]
        public IActionResult GetReportList()
        {
            try
            {
                var report = _repository.GetReportList();

                return Ok(new
                {
                    success = true,
                    message = "Report list retrieved successfully.",
                    data = report
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while getting plants.");

                return StatusCode(500, new
                {
                    success = false,
                    message = "An error occurred while getting plants."
                });
            }
             
        }

        [HttpGet("GetCollectorReportList")]
        public IActionResult GetCollectorReportList()
        {
            try
            {
                var collectorReport = _repository.GetCollectorReportList();
                return Ok(new
                {
                    success = true,
                    message = "Collector report list retrieved successfully.",
                    data = collectorReport
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while getting collector reports.");
                return StatusCode(500, new
                {
                    success = false,
                    message = "An error occurred while getting collector reports."
                });
            }
        }

       // DELETE api/automail/5  (soft delete)
       [HttpDelete("DeleteConfiguration/{id:int}")]
       [ProducesResponseType(StatusCodes.Status204NoContent)]
       [ProducesResponseType(StatusCodes.Status404NotFound)]
        public IActionResult Delete(int id)
        {
            try
            {
                var removed = _repository.Remove(id);
                if (removed)
                {
                    return NoContent();
                }
                else
                {
                    return NotFound($"Automail configuration with Id {id} not found.");
                }
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
            {
                return NotFound(ex.Message);
            }
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        // The repository returns the same object it received, which still holds the
        // plain-text password. Never echo it back to the client.
        private static AutomailDetail HidePassword(AutomailDetail automail)
        {
            automail.FromPassword = null;
            return automail;
        }

        
        private static string Validate(AutomailDetail automail, bool requirePassword)
        {
            if (automail == null)
                return "Request body is required.";

            if (string.IsNullOrWhiteSpace(automail.FromEmail))
                return "FromEmail is required.";

            if (requirePassword && string.IsNullOrWhiteSpace(automail.FromPassword))
                return "FromPassword is required.";

            if (string.IsNullOrWhiteSpace(automail.Subject))
                return "Subject is required.";

            if (automail.ToMailL == null || !automail.ToMailL.Any(t => !string.IsNullOrWhiteSpace(t.Tomail)))
                return "At least one To email is required.";

            return null;
        }
    }
}