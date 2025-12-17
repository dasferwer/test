using System;
using System.Net;
using System.Web.Http;
using DatabaseInfoService.Infrastructure;
using DatabaseInfoService.Models;

namespace DatabaseInfoService.Controllers
{
    [RoutePrefix("api/connection")]
    public class ConnectionController : ApiController
    {
        private readonly ConnectionManager _connectionManager;

        public ConnectionController(ConnectionManager connectionManager)
        {
            _connectionManager = connectionManager ?? throw new ArgumentNullException(nameof(connectionManager));
        }

        [HttpPost]
        [Route("open")]
        public IHttpActionResult OpenConnection(OpenConnectionRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.ConnectionString))
            {
                return BadRequest("Valid connection string is required.");
            }

            var response = _connectionManager.OpenConnection(request.ConnectionString);
            return BuildResult(response);
        }

        [HttpGet]
        [Route("version")]
        public IHttpActionResult GetSqlServerVersion()
        {
            var response = _connectionManager.GetSqlServerVersion();
            return BuildResult(response);
        }

        [HttpPost]
        [Route("close")]
        public IHttpActionResult CloseConnection()
        {
            var response = _connectionManager.CloseConnection();
            return BuildResult(response);
        }

        private IHttpActionResult BuildResult(OperationResult result)
        {
            if (result == null)
            {
                return InternalServerError();
            }

            if (result.IsSuccessful)
            {
                return Ok(result);
            }

            return Content(HttpStatusCode.BadRequest, result);
        }
    }
}
