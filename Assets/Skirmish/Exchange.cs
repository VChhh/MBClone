using System;
using UnityEngine;

namespace Briarwatch
{
    public enum JournalEntry { Deposit, Withdraw, Borrow, Repay }

    public sealed partial class Marches
    {
        // A single account shared by the town guilds. Count coin-days, so depositing
        // just before the end of a week does not earn a whole week's interest.
        public const int Principal=200, Repayment=220, Term=14, Instalment=10;
        public int savings, creditDays, balanceDue, dueDay;
        public int[] marketDays=new int[Sites], quotes=new int[Sites*Goods];

        bool AtGuild()
        {
            if(Away() || Halted()) return false;
            if(!Welcome || Site.type!=SiteType.Town)
            {
                message="Visit a friendly town to use the guild.";
                return false;
            }
            return true;
        }

        public void Account(JournalEntry entry)
        {
            if(!AtGuild()) return;
            switch(entry)
            {
                case JournalEntry.Deposit:
                    if(balanceDue>0){message="Clear the loan before making a deposit.";return;}
                    if(savings>=10000){message="The vault holds at most 10000 crowns.";return;}
                    int pay=Mathf.Min(100,10000-savings);
                    if(!Pay(pay))return;
                    savings+=pay;
                    message=$"Deposited {pay} crowns.";
                    break;
                case JournalEntry.Withdraw:
                    if(savings==0){message="Your vault is empty.";return;}
                    int draw=Mathf.Min(100,savings);
                    savings-=draw;crowns+=draw;
                    message=$"Withdrew {draw} crowns.";
                    break;
                case JournalEntry.Borrow:
                    if(balanceDue>0){message="You already have a loan.";return;}
                    if(savings>0){message="Withdraw your savings before borrowing.";return;}
                    crowns+=Principal;balanceDue=Repayment;dueDay=day+Term;
                    message=$"Received {Principal} crowns. Repay {Repayment} by day {dueDay}.";
                    break;
                case JournalEntry.Repay:
                    if(balanceDue==0){message="You owe the guild nothing.";return;}
                    if(crowns==0){message="You have no crowns to repay.";return;}
                    int paid=Mathf.Min(crowns,balanceDue);
                    crowns-=paid;balanceDue-=paid;
                    if(balanceDue==0) dueDay=0;
                    message=$"Repaid {paid} crowns.";
                    break;
            }
        }

        void SettleAccounts()
        {
            creditDays+=Mathf.Min(1000,savings);
            savings=Mathf.Min(10000,savings+creditDays/700);
            creditDays%=700;
            if(balanceDue==0 || day<=dueDay) return;
            int paid=Mathf.Min(Instalment,Mathf.Min(crowns,balanceDue));
            if(paid<=0) return;
            crowns-=paid;balanceDue-=paid;
            if(balanceDue==0) dueDay=0;
            Tell($"The guild collected {paid} crowns. Balance due {balanceDue}.");
        }

        // Keep the last buy quotes, including local discounts. A sale always
        // brings two crowns less. Distant markets must never reveal live prices.
        void NotePrices()
        {
            if(afield || Wanted(Site.owner)) return;
            marketDays[here]=day;
            for(int i=0;i<Goods;i++) quotes[here*Goods+i]=Price(i);
        }

        public int Quote(int site,int good)
        {
            if(!afield && site==here && !Wanted(Site.owner)) return Price(good);
            return marketDays[site]>0?quotes[site*Goods+good]:0;
        }

        bool ExchangeValid()
        {
            if(savings is <0 or >10000 || creditDays is <0 or >=700 || balanceDue is <0 or >Repayment ||
               (balanceDue==0?dueDay!=0:savings>0 || dueDay<=0 || dueDay-day>Term)) return false;
            if(marketDays?.Length!=Sites || quotes?.Length!=Sites*Goods) return false;
            for(int s=0;s<Sites;s++)
            {
                if(marketDays[s]<0 || marketDays[s]>day)return false;
                for(int i=0;i<Goods;i++)
                {
                    int p=quotes[s*Goods+i];
                    if(marketDays[s]==0?p!=0:p is <3 or >100) return false;
                }
            }
            return true;
        }
    }
}
