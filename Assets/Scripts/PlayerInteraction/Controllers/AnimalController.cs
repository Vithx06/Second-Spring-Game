using System;
using SecondSpring.Application.Services;
using SecondSpring.Domain.Animals;

namespace SecondSpring.UnityGame
{
    public sealed class AnimalController
    {
        public AnimalPenRegistry Registry { get; }
        public AnimalService Service { get; }

        public AnimalController(AnimalPenRegistry registry, AnimalService service)
        {
            Registry = registry ?? throw new ArgumentNullException(nameof(registry));
            Service = service ?? throw new ArgumentNullException(nameof(service));
        }
    }
}
