using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using webmvc.Models;
namespace webmvc.Controllers
{
    public class DefaultController : ApiController
    {
        // GET api/default
        DO_AN_GIOVANNIEntities5 data = new DO_AN_GIOVANNIEntities5();
        public IEnumerable<SANPHAM> Get()
        {
            List<SANPHAM> ds = data.SANPHAMs.ToList();
            //foreach (var k in ds)
            //{
            //    k.DONHANGs = null;
            //}
            return ds;
        }

        // GET api/default/5
        public string Get(int id)
        {
            return "value";
        }

        // POST api/default
        public void Post([FromBody]string value)
        {
        }

        // PUT api/default/5
        public void Put(int id, [FromBody]string value)
        {
        }

        // DELETE api/default/5
        public void Delete(int id)
        {
        }
    }
}
