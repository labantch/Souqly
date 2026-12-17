using System;
using System.Collections.Generic;
using System.Text;

namespace Souqly.Business.DTOs.Cart
{
    public class CartDto
    {
        public List<CartItemDto> Items { get; set; } = new();
        public  decimal TotalPrice { get; set; }
    }
}
