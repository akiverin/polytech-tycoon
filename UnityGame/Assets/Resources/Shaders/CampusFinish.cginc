#ifndef CAMPUS_FINISH_INCLUDED
#define CAMPUS_FINISH_INCLUDED
// Packed masks as ordered by CampusFinish. A neutral midtone preserves the authored palette.
half CampusFinishTone(half4 samples, half finish)
{
    half value=finish<1.5 ? samples.r : finish<2.5 ? samples.g : finish<3.5 ? samples.b : samples.a;
    half amplitude=finish>2.5 && finish<3.5 ? .26h : .37h;
    return 1.0h+(value-.5h)*amplitude;
}
#endif
