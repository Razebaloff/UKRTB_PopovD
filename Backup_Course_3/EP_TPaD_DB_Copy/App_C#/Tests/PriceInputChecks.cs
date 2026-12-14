using LP_PopovD_App;
void Check(bool ok,string name){if(!ok)throw new Exception(name);}
foreach(string input in new[]{"","-1","-0,01","abc","1,001","1.2.3","1,","10000000000","NaN","1 000"})
    Check(!OrderPriceInput.TryParse(input,out _,out string reason)&&reason.Length>0,"Invalid: "+input);
foreach(var test in new[]{("0",0m),("1000",1000m),("1000,25",1000.25m),("1000.25",1000.25m),("9999999999,99",9999999999.99m)})
    Check(OrderPriceInput.TryParse(test.Item1,out decimal actual,out _)&&actual==test.Item2,"Valid: "+test.Item1);
Console.WriteLine("OK: 15 price input checks.");
