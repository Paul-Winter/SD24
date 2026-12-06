using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TeachersAssistant
{
    public class OverdueItem
    {
        public int Id { get; set; }
        public string Subject { get; set; }
        public DateTime Date { get; set; }
        public int Mark { get; set; }
        public bool Retake { get; set; } // true, если можно пересдать
    }
}
