using System;

namespace Domain;

public class Address
{
    public string Town;
    public string Street;
    public string District;
    public int PostCode;

    public Address(string town, string street, string district, int postcode)
    {
        this.Town = town;
        this.Street = street;
        this.District = district;
        this.PostCode = postcode;
    }
    public override bool Equals(object obj)
    {
        //
        // See the full list of guidelines at
        //   http://go.microsoft.com/fwlink/?LinkID=85237
        // and also the guidance for operator== at
        //   http://go.microsoft.com/fwlink/?LinkId=85238
        //
        
        if (obj == null || GetType() != obj.GetType())
        {
            return false;
        }
        
        // TODO: write your implementation of Equals() here
        throw new System.NotImplementedException();
        return base.Equals (obj);
    }
    
    // override object.GetHashCode
    public override int GetHashCode()
    {
        // TODO: write your implementation of GetHashCode() here
        throw new System.NotImplementedException();
        return base.GetHashCode();
    }

    public Address ChangeAddress()
    {
        return new Address;
    }
}