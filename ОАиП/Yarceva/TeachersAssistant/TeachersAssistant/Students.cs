using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TeachersAssistant
{
    public class Students
    {
        public int Id { get; set; }
        public string FullName { get; set; }      
        public string StudentsGroup { get; set; }     
        public int OverdueHWCount { get; set; }
        public int NonAttestationCount { get; set; }
        public int LatenessCount { get; set; }
        public double AverageHWMarks { get; set; }
        public double AverageCWMarks { get; set; }
    }
}
