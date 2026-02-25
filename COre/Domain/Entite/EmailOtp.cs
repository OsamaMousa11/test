using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace COre.Domain.Entite
{
  
        public class EmailOtp
        {
            public int Id { get; set; }

            public string Email { get; set; }

            public string Code { get; set; }

            public DateTime ExpirationTime { get; set; }

            public bool IsUsed { get; set; }
        }

    
}
