using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using MvcApplication1.Models;
namespace MvcApplication1.Controllers
{
    public class Default1Controller : ApiController
    {
        // GET api/default1
        DO_AN_GIOVANNIEntities data = new DO_AN_GIOVANNIEntities();

        public IEnumerable<SANPHAM> Get()
        {

            return data.SANPHAM.ToList();
          
           
        }

        // GET api/default1/5
        public string Get(int id)
        {
            return "value";
        }

        // POST api/default1
        public void Post([FromBody]string value)
        {
        }

        // PUT api/default1/5
        public void Put(int id, [FromBody]string value)
        {
        }

        // DELETE api/default1/5
        public void Delete(int id)
        {
        }
    }
}
